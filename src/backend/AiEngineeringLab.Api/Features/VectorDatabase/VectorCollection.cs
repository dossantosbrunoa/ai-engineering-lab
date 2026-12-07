using AiEngineeringLab.Api.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Pgvector;

namespace AiEngineeringLab.Api.Features.VectorDatabase;

/// <summary>A result, or the stable error to send back.</summary>
public sealed record Outcome<T>(T? Value, LabError? Error) where T : class
{
    public static Outcome<T> Success(T value) => new(value, null);

    public static Outcome<T> Failure(string code, string? field = null, Dictionary<string, object>? parameters = null) =>
        new(null, new LabError(code, field, parameters));
}

/// <summary>The lab's PostgreSQL data source, with pgvector's type mapping. Creating it does not connect.</summary>
public sealed class VectorDatabaseDataSource(IOptions<VectorDatabaseOptions> options) : IAsyncDisposable
{
    public NpgsqlDataSource DataSource { get; } = Create(options.Value.ConnectionString);

    private static NpgsqlDataSource Create(string connectionString)
    {
        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.UseVector();
        return builder.Build();
    }

    public ValueTask DisposeAsync() => DataSource.DisposeAsync();

    /// <summary>
    /// Opens and closes one connection. Any failure here means the database cannot be reached, even when it shows up
    /// as a timeout (on Windows a refused connection ends with the connection timeout), so it is not confused with a
    /// slow query (DATABASE_TIMEOUT).
    /// </summary>
    public async Task EnsureReachableAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await DataSource.OpenConnectionAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException or System.Net.Sockets.SocketException)
        {
            throw new DatabaseUnavailableException(exception);
        }
    }
}

/// <summary>
/// What the background loading has to do: the passages of the target that are not stored yet, in corpus order, and
/// how many are stored already.
/// </summary>
public sealed record SeedPlan(int TargetSize, Corpus Corpus, IReadOnlyList<CorpusRecord> Missing, int Stored);

/// <summary>The lab database could not be reached (DATABASE_UNAVAILABLE).</summary>
public sealed class DatabaseUnavailableException(Exception inner) : Exception("The lab database could not be reached.", inner);

/// <summary>
/// Stores the passages and their embeddings: database preparation, status and the loading from the local corpus. It also
/// embeds the learner's search text with the same model, which is never stored.
/// </summary>
public sealed class VectorCollection(
    VectorDatabaseDbContext context,
    VectorDatabaseDataSource database,
    CorpusReader corpusReader,
    VectorDatabaseOllamaClient ollama,
    VectorIndexes indexes,
    SeedJob seedJob,
    IOptions<VectorDatabaseOptions> options,
    ILogger<VectorCollection> logger)
{
    public async Task<StatusResponse> StatusAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var corpusResult = await corpusReader.LoadAsync(cancellationToken);
        var corpus = corpusResult.Corpus;
        var corpusStatus = new CorpusStatus(
            corpus is not null, corpusResult.ErrorCode, corpusResult.Reason, corpus?.Records.Count ?? 0,
            corpus?.Sha256, corpus?.Source, corpus?.Snapshot, corpus?.Revision);
        // Only the sizes the corpus can fill are offered.
        IReadOnlyList<int> sizes = corpus is null
            ? VectorDatabaseLimits.TargetSizes
            : [.. VectorDatabaseLimits.TargetSizes.Where(size => size <= corpus.Records.Count)];
        var empty = new StatusResponse(
            false, false, null, corpusStatus, sizes, 0, 0, settings.Model,
            VectorDatabaseOllamaClient.DocumentProfile, null, [Unbuilt(VectorDatabaseMethods.Hnsw), Unbuilt(VectorDatabaseMethods.IvfFlat)],
            seedJob.Progress);

        try
        {
            await database.EnsureReachableAsync(cancellationToken);
        }
        catch (DatabaseUnavailableException exception)
        {
            logger.LogInformation("The lab database is not reachable ({ExceptionType})", exception.InnerException!.GetType().Name);
            return empty;
        }

        if (!await IsPreparedAsync(cancellationToken)) return empty with { DatabaseReachable = true };

        var targetIds = corpus?.Records.Take(sizes.Count > 0 ? sizes.Max() : 0).Select(record => record.Id).ToArray() ?? [];
        var seedRecords = await context.Records.CountAsync(record => record.Kind == VectorRecord.SeedKind, cancellationToken);
        // Without a usable corpus, the stored passages cannot be matched to it, so all of them count: a collection that
        // was loaded completely stays searchable after the corpus files are removed or moved (the search does not read them).
        var seedInTarget = corpus is null
            ? seedRecords
            : await context.Records.CountAsync(record => record.SourceId != null && targetIds.Contains(record.SourceId), cancellationToken);

        return new StatusResponse(
            true, true, await PgvectorVersionAsync(cancellationToken), corpusStatus, sizes,
            seedRecords, seedInTarget, settings.Model, VectorDatabaseOllamaClient.DocumentProfile,
            await StoredDigestAsync(cancellationToken), await indexes.StatusAsync(cancellationToken), seedJob.Progress);
    }

    /// <summary>Applies pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task<StatusResponse> PrepareAsync(CancellationToken cancellationToken)
    {
        await database.EnsureReachableAsync(cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);
        // The vector type was created by the migration; connections opened before it must learn about it.
        await database.DataSource.ReloadTypesAsync(cancellationToken);
        return await StatusAsync(cancellationToken);
    }

    /// <summary>True when every migration is applied. Every data operation starts here, after a reachability check.</summary>
    public async Task<bool> IsPreparedAsync(CancellationToken cancellationToken)
    {
        await database.EnsureReachableAsync(cancellationToken);
        return !(await context.Database.GetPendingMigrationsAsync(cancellationToken)).Any();
    }

    /// <summary>
    /// The checks made before the background loading starts, inside the learner's request, so a problem is reported at
    /// once: the database is prepared, the corpus is valid and has enough passages, the stored passages come from the
    /// same corpus and the same model. Returns the passages of the target that are not stored yet, in corpus order.
    /// </summary>
    public async Task<Outcome<SeedPlan>> PrepareSeedAsync(int targetSize, CancellationToken cancellationToken)
    {
        if (!await IsPreparedAsync(cancellationToken)) return Outcome<SeedPlan>.Failure(VectorDatabaseErrorCodes.DatabaseNotPrepared);

        var corpusResult = await corpusReader.LoadAsync(cancellationToken);
        if (corpusResult.Corpus is not { } corpus) return CorpusFailure<SeedPlan>(corpusResult);
        if (corpus.Records.Count < targetSize)
        {
            return Outcome<SeedPlan>.Failure(VectorDatabaseErrorCodes.CorpusInvalid, parameters: new() { ["reason"] = CorpusInvalidReasons.Count });
        }

        var storedCorpora = await context.Records
            .Where(record => record.Kind == VectorRecord.SeedKind && record.CorpusSha256 != null)
            .Select(record => record.CorpusSha256!).Distinct().ToListAsync(cancellationToken);
        if (storedCorpora.Any(sha => sha != corpus.Sha256)) return Outcome<SeedPlan>.Failure(VectorDatabaseErrorCodes.CorpusMismatch);

        var (_, digestError) = await CheckDigestAsync(cancellationToken);
        if (digestError is not null) return new(null, digestError);

        var target = corpus.Records.Take(targetSize).ToList();
        var stored = await StoredSourceIdsAsync([.. target.Select(record => record.Id)], cancellationToken);
        var missing = target.Where(record => !stored.Contains(record.Id)).ToList();
        return Outcome<SeedPlan>.Success(new SeedPlan(targetSize, corpus, missing, targetSize - missing.Count));
    }

    /// <summary>
    /// The background loading (<see cref="SeedJob"/>): embeds the missing passages in batches of
    /// <see cref="VectorDatabaseOptions.SeedBatchSize"/> and stores each batch in one transaction, then builds every
    /// index that is not ready. No transaction is held while Ollama works. Inserting the same passage twice is
    /// impossible (unique source ID, ON CONFLICT DO NOTHING), so a repeated or interrupted loading never duplicates
    /// rows, and a cancelled loading keeps every committed batch. In the transaction that stores the first new
    /// passages, it drops the indexes, which would be rebuilt for the new size anyway; if the first batch cannot be
    /// embedded or stored, the collection and its indexes stay as they were. Returns the error that stopped it, or null.
    /// </summary>
    public async Task<LabError?> RunSeedAsync(
        SeedPlan plan, Action<int> onCommitted, Action<string> onBuildingIndex, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var indexesDropped = false;
        var committed = plan.Stored;
        foreach (var batch in plan.Missing.Chunk(settings.SeedBatchSize))
        {
            var (embeddings, digest, error) = await EmbedAsync(
                token => ollama.EmbedDocumentsAsync([.. batch.Select(record => record.Text)], token, settings.SeedTimeout), cancellationToken);
            if (error is not null) return error;

            await using (var connection = await database.DataSource.OpenConnectionAsync(cancellationToken))
            await using (var transaction = await connection.BeginTransactionAsync(cancellationToken))
            {
                // DDL is transactional in PostgreSQL: the indexes are dropped only if this first batch is stored.
                if (!indexesDropped) await VectorIndexes.DropAllAsync(connection, transaction, cancellationToken);

                for (var i = 0; i < batch.Length; i++)
                {
                    await InsertAsync(connection, batch[i], plan.Corpus, embeddings![i], digest!, cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);
            }

            indexesDropped = true;
            committed += batch.Length;
            onCommitted(committed);
        }

        await indexes.BuildPendingAsync(onBuildingIndex, settings.IndexBuildTimeout, cancellationToken);
        return null;
    }

    /// <summary>
    /// Embeds the learner's search text, unchanged, with the query profile. The model digest must match the stored
    /// vectors, so the text and the passages are compared in the same vector space.
    /// </summary>
    public async Task<(float[]? Embedding, LabError? Error)> EmbedQueryAsync(string text, CancellationToken cancellationToken)
    {
        var (embeddings, _, error) = await EmbedAsync(token => ollama.EmbedQueryAsync(text, token), cancellationToken);
        return (embeddings?[0], error);
    }

    /// <summary>The attribution of a stored passage, or null when its metadata is incomplete.</summary>
    public static RecordSource? Source(
        string? sourceId, string? articleId, string? title, string? url, string? language, string? dataset, string? snapshot, string? revision) =>
        sourceId is null || articleId is null || title is null || url is null || language is null || dataset is null || snapshot is null || revision is null
            ? null
            : new RecordSource(sourceId, articleId, title, url, language, dataset, snapshot, revision);

    public static string TextStart(string content) =>
        content.Length <= VectorDatabaseLimits.TextStartLength ? content : content[..VectorDatabaseLimits.TextStartLength];

    /// <summary>Reads the model digest from Ollama and checks it against the stored vectors.</summary>
    private async Task<(string? Digest, LabError? Error)> CheckDigestAsync(CancellationToken cancellationToken)
    {
        var digestResult = await ollama.GetModelDigestAsync(cancellationToken);
        if (digestResult.ErrorCode is { } digestError) return (null, OllamaError(digestError));

        var storedDigest = await StoredDigestAsync(cancellationToken);
        if (storedDigest is not null && storedDigest != digestResult.Digest)
        {
            return (null, new LabError(VectorDatabaseErrorCodes.EmbeddingModelChanged, Parameters: new Dictionary<string, object>
            {
                ["storedDigest"] = storedDigest[..Math.Min(12, storedDigest.Length)],
                ["currentDigest"] = digestResult.Digest![..Math.Min(12, digestResult.Digest!.Length)],
            }));
        }

        return (digestResult.Digest, null);
    }

    /// <summary>Checks the model digest against the stored vectors, then embeds.</summary>
    private async Task<(IReadOnlyList<float[]>? Embeddings, string? Digest, LabError? Error)> EmbedAsync(
        Func<CancellationToken, Task<EmbeddingBatchResult>> embed, CancellationToken cancellationToken)
    {
        var (digest, digestError) = await CheckDigestAsync(cancellationToken);
        if (digestError is not null) return (null, null, digestError);

        var result = await embed(cancellationToken);
        return result.ErrorCode is { } embedError
            ? (null, null, OllamaError(embedError))
            : (result.Embeddings, digest, null);
    }

    private LabError OllamaError(string code) => code == VectorDatabaseErrorCodes.ModelNotAvailable
        ? new LabError(code, Parameters: new Dictionary<string, object> { ["model"] = options.Value.Model })
        : new LabError(code);

    private async Task<string?> StoredDigestAsync(CancellationToken cancellationToken) =>
        await context.Records.Select(record => record.ModelDigest).FirstOrDefaultAsync(cancellationToken);

    private async Task<HashSet<string>> StoredSourceIdsAsync(string[] ids, CancellationToken cancellationToken) =>
        (await context.Records.Where(record => record.SourceId != null && ids.Contains(record.SourceId))
            .Select(record => record.SourceId!).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);

    private async Task<string?> PgvectorVersionAsync(CancellationToken cancellationToken)
    {
        await using var command = database.DataSource.CreateCommand("SELECT extversion FROM pg_extension WHERE extname = 'vector'");
        return await command.ExecuteScalarAsync(cancellationToken) as string;
    }

    private async Task<int> InsertAsync(
        NpgsqlConnection connection, CorpusRecord record, Corpus corpus, float[] embedding, string digest, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            $"""
            INSERT INTO {VectorDatabaseDbContext.RecordsTable}
                (kind, source_id, article_id, title, source_url, language, dataset_source, dataset_snapshot, dataset_revision, corpus_sha256,
                 content, {VectorDatabaseDbContext.HnswColumn}, {VectorDatabaseDbContext.IvfflatColumn}, model_tag, model_digest, embedding_profile)
            VALUES ('seed', @sourceId, @articleId, @title, @url, @language, @dataset, @snapshot, @revision, @corpusSha,
                    @content, @embedding, @embedding, @model, @digest, @profile)
            ON CONFLICT (source_id) DO NOTHING
            """, connection);
        command.Parameters.AddWithValue("sourceId", record.Id);
        command.Parameters.AddWithValue("articleId", record.ArticleId);
        command.Parameters.AddWithValue("title", record.Title);
        command.Parameters.AddWithValue("url", record.SourceUrl);
        command.Parameters.AddWithValue("language", record.Language);
        command.Parameters.AddWithValue("dataset", corpus.Source);
        command.Parameters.AddWithValue("snapshot", corpus.Snapshot);
        command.Parameters.AddWithValue("revision", corpus.Revision);
        command.Parameters.AddWithValue("corpusSha", corpus.Sha256);
        command.Parameters.AddWithValue("content", record.Text);
        command.Parameters.AddWithValue("embedding", new Vector(embedding));
        command.Parameters.AddWithValue("model", options.Value.Model);
        command.Parameters.AddWithValue("digest", digest);
        command.Parameters.AddWithValue("profile", VectorDatabaseOllamaClient.DocumentProfile);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static Outcome<T> CorpusFailure<T>(CorpusLoadResult result) where T : class =>
        result.Reason is { } reason
            ? Outcome<T>.Failure(result.ErrorCode!, parameters: new() { ["reason"] = reason })
            : Outcome<T>.Failure(result.ErrorCode!);

    private static IndexStatus Unbuilt(string method) => new(method, false, null, null, null, null, null, null);
}
