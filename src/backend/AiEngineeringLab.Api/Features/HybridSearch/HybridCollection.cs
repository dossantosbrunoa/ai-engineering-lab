using AiEngineeringLab.Api.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Pgvector;

namespace AiEngineeringLab.Api.Features.HybridSearch;

/// <summary>A result, or the stable error to send back.</summary>
public sealed record Outcome<T>(T? Value, LabError? Error) where T : class
{
    public static Outcome<T> Success(T value) => new(value, null);

    public static Outcome<T> Failure(string code, string? field = null, Dictionary<string, object>? parameters = null) =>
        new(null, new LabError(code, field, parameters));
}

/// <summary>This lab's PostgreSQL data source, with pgvector's type mapping. Creating it does not connect.</summary>
public sealed class HybridSearchDataSource(IOptions<HybridSearchOptions> options) : IAsyncDisposable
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
    /// as a timeout, so it is not confused with a slow query (DATABASE_TIMEOUT).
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

/// <summary>The lab database could not be reached (DATABASE_UNAVAILABLE).</summary>
public sealed class DatabaseUnavailableException(Exception inner) : Exception("The lab database could not be reached.", inner);

/// <summary>What the background loading has to do: the corpus passages not stored yet, in corpus order.</summary>
public sealed record SeedPlan(Corpus Corpus, IReadOnlyList<CorpusRecord> Missing, int Stored);

/// <summary>
/// The stored collection, checked as a whole: complete when every expected passage is stored, from the collection's
/// corpus and model digest.
/// </summary>
public sealed record StoredCollection(CollectionInfo? Info, int StoredCount, bool Consistent)
{
    public bool Complete => Info is { } info && Consistent && StoredCount == info.ExpectedCount;
}

/// <summary>
/// Stores the passages and their embeddings in this lab's schema: database preparation, status and the loading from
/// the local corpus. It also embeds the learner's search text with the same model; the text is never stored.
/// </summary>
public sealed class HybridCollection(
    HybridSearchDbContext context,
    HybridSearchDataSource database,
    CorpusReader corpusReader,
    ExampleSearches exampleSearches,
    HybridSearchOllamaClient ollama,
    SeedJob seedJob,
    IOptions<HybridSearchOptions> options,
    ILogger<HybridCollection> logger)
{
    public async Task<StatusResponse> StatusAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var corpusResult = await corpusReader.LoadAsync(cancellationToken);
        var corpus = corpusResult.Corpus;
        var corpusStatus = new CorpusStatus(
            corpus is not null, corpusResult.ErrorCode, corpusResult.Reason, corpus?.Records.Count ?? 0,
            corpus?.Sha256, corpus?.Source, corpus?.Snapshot, corpus?.Revision);
        var examples = await exampleSearches.LoadAsync(cancellationToken);
        var empty = new StatusResponse(
            false, false, corpusStatus, new CollectionStatus(null, 0, null, null, null, null), false, settings.Model,
            HybridSearchOllamaClient.DocumentProfile, seedJob.Progress, [],
            examples.Unavailable ?? ExamplesUnavailableReasons.CollectionNotReady);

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

        var stored = await StoredAsync(cancellationToken);
        var info = stored.Info;
        var (summaries, unavailable) = await UsableExamplesAsync(examples, stored, cancellationToken);
        var mismatch = corpus is not null && await ComesFromAnotherCorpusAsync(info, corpus, cancellationToken);
        return new StatusResponse(
            true, true, corpusStatus,
            new CollectionStatus(info?.ExpectedCount, stored.StoredCount, info?.CorpusSha256, info?.ModelTag, info?.ModelDigest, info?.EmbeddingProfile),
            mismatch, settings.Model, HybridSearchOllamaClient.DocumentProfile, seedJob.Progress, summaries, unavailable);
    }

    /// <summary>Applies this lab's pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task<StatusResponse> PrepareAsync(CancellationToken cancellationToken)
    {
        await database.EnsureReachableAsync(cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);
        // The vector type may have been created by the migration; connections opened before it must learn about it.
        await database.DataSource.ReloadTypesAsync(cancellationToken);
        return await StatusAsync(cancellationToken);
    }

    /// <summary>True when every migration of this lab is applied. Every data operation starts here, after a reachability check.</summary>
    public async Task<bool> IsPreparedAsync(CancellationToken cancellationToken)
    {
        await database.EnsureReachableAsync(cancellationToken);
        return !(await context.Database.GetPendingMigrationsAsync(cancellationToken)).Any();
    }

    /// <summary>The collection row, the stored count and whether every stored row comes from its corpus and model digest.</summary>
    public async Task<StoredCollection> StoredAsync(CancellationToken cancellationToken)
    {
        var info = await context.Collection.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        var count = await context.Passages.CountAsync(cancellationToken);
        var consistent = info is not null && !await context.Passages.AnyAsync(
            passage => passage.CorpusSha256 != info.CorpusSha256 || passage.ModelDigest != info.ModelDigest, cancellationToken);
        return new StoredCollection(info, count, consistent);
    }

    /// <summary>
    /// True when the stored collection cannot belong to this corpus: its collection row or a stored passage has another
    /// corpus SHA-256, or passages are stored without the collection row. Such passages come from a loading this lab
    /// did not record (the row is written before the first batch), so their corpus cannot be trusted either. Used by the
    /// status, so the page can say it at once, and by the start of a loading, which refuses it (CORPUS_MISMATCH).
    /// </summary>
    public async Task<bool> ComesFromAnotherCorpusAsync(CollectionInfo? info, Corpus corpus, CancellationToken cancellationToken)
    {
        var storedCorpora = await context.Passages.Select(passage => passage.CorpusSha256).Distinct().ToListAsync(cancellationToken);
        return (info is not null && info.CorpusSha256 != corpus.Sha256) || storedCorpora.Any(sha => sha != corpus.Sha256) ||
            (info is null && storedCorpora.Count > 0);
    }

    /// <summary>
    /// The checks made before the background loading starts, inside the learner's request, so a problem is reported at
    /// once: the database is prepared, the corpus is valid, the stored passages come from the same corpus and the same
    /// model. Then it writes the collection row and returns the passages that are not stored yet, in corpus order.
    /// </summary>
    public async Task<Outcome<SeedPlan>> PrepareSeedAsync(CancellationToken cancellationToken)
    {
        if (!await IsPreparedAsync(cancellationToken)) return Outcome<SeedPlan>.Failure(HybridSearchErrorCodes.DatabaseNotPrepared);

        var corpusResult = await corpusReader.LoadAsync(cancellationToken);
        if (corpusResult.Corpus is not { } corpus)
        {
            return corpusResult.Reason is { } reason
                ? Outcome<SeedPlan>.Failure(corpusResult.ErrorCode!, parameters: new() { ["reason"] = reason })
                : Outcome<SeedPlan>.Failure(corpusResult.ErrorCode!);
        }

        var info = await context.Collection.SingleOrDefaultAsync(cancellationToken);
        if (await ComesFromAnotherCorpusAsync(info, corpus, cancellationToken))
        {
            return Outcome<SeedPlan>.Failure(HybridSearchErrorCodes.CorpusMismatch);
        }

        var (digest, digestError) = await CheckDigestAsync(info?.ModelDigest, cancellationToken);
        if (digestError is not null) return new(null, digestError);

        if (info is null)
        {
            context.Collection.Add(new CollectionInfo
            {
                Id = 1, CorpusSha256 = corpus.Sha256, ExpectedCount = corpus.Records.Count, ModelTag = options.Value.Model,
                ModelDigest = digest!, EmbeddingProfile = HybridSearchOllamaClient.DocumentProfile,
            });
            await context.SaveChangesAsync(cancellationToken);
        }

        var stored = (await context.Passages.Select(passage => passage.SourceId).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);
        var missing = corpus.Records.Where(record => !stored.Contains(record.Id)).ToList();
        return Outcome<SeedPlan>.Success(new SeedPlan(corpus, missing, corpus.Records.Count - missing.Count));
    }

    /// <summary>
    /// The background loading (<see cref="SeedJob"/>): embeds the missing passages in batches of
    /// <see cref="HybridSearchOptions.SeedBatchSize"/> with the document profile and stores each batch in one
    /// transaction. No transaction is held while Ollama works. Inserting the same passage twice is impossible (unique
    /// source ID, ON CONFLICT DO NOTHING), so a repeated or interrupted loading never duplicates rows, and a cancelled
    /// loading keeps every committed batch. Returns the error that stopped it, or null.
    /// </summary>
    public async Task<LabError?> RunSeedAsync(SeedPlan plan, Action<int> onCommitted, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var info = await context.Collection.AsNoTracking().SingleAsync(cancellationToken);
        var committed = plan.Stored;
        foreach (var batch in plan.Missing.Chunk(settings.SeedBatchSize))
        {
            var (_, digestError) = await CheckDigestAsync(info.ModelDigest, cancellationToken);
            if (digestError is not null) return digestError;

            var result = await ollama.EmbedDocumentsAsync([.. batch.Select(record => record.Text)], cancellationToken, settings.SeedTimeout);
            if (result.ErrorCode is { } embedError) return OllamaError(embedError);

            await using (var connection = await database.DataSource.OpenConnectionAsync(cancellationToken))
            await using (var transaction = await connection.BeginTransactionAsync(cancellationToken))
            {
                for (var i = 0; i < batch.Length; i++)
                {
                    await InsertAsync(connection, batch[i], plan.Corpus, result.Embeddings![i], info.ModelDigest, cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);
            }

            committed += batch.Length;
            onCommitted(committed);
        }

        return null;
    }

    /// <summary>
    /// Reads the current model digest and checks it against the collection's. Done before a search embeds its text,
    /// outside the measured embedding time, so the text and the passages are compared in the same vector space.
    /// </summary>
    public async Task<LabError?> CheckModelAsync(string storedDigest, CancellationToken cancellationToken) =>
        (await CheckDigestAsync(storedDigest, cancellationToken)).Error;

    /// <summary>Embeds the learner's search text, unchanged, with the query profile. The caller has checked the model digest.</summary>
    public async Task<(float[]? Embedding, LabError? Error)> EmbedQueryAsync(string text, CancellationToken cancellationToken)
    {
        var result = await ollama.EmbedQueryAsync(text, cancellationToken);
        return result.ErrorCode is { } error ? (null, OllamaError(error)) : (result.Embeddings![0], null);
    }

    /// <summary>
    /// The example searches the page may offer: only when the file is valid, the collection is complete, the file was
    /// judged for the stored corpus and every judged passage is stored. Otherwise the reason.
    /// </summary>
    public async Task<(IReadOnlyList<ExampleSummary> Examples, string? Unavailable)> UsableExamplesAsync(
        ExampleLoadResult examples, StoredCollection stored, CancellationToken cancellationToken)
    {
        if (examples.File is not { } file) return ([], examples.Unavailable);
        if (!stored.Complete) return ([], ExamplesUnavailableReasons.CollectionNotReady);

        var storedIds = (await context.Passages.Select(passage => passage.SourceId).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);
        var problem = ExampleSearches.CheckAgainst(file, stored.Info!.CorpusSha256, storedIds);
        return problem is null
            ? ([.. file.Examples.Select(example => new ExampleSummary(example.Id, example.Text, example.Language, example.Category))], null)
            : ([], problem);
    }

    /// <summary>The first characters of a passage, never ending in the middle of a surrogate pair.</summary>
    public static string TextStart(string content)
    {
        if (content.Length <= HybridSearchLimits.TextStartLength) return content;
        var length = char.IsHighSurrogate(content[HybridSearchLimits.TextStartLength - 1])
            ? HybridSearchLimits.TextStartLength - 1
            : HybridSearchLimits.TextStartLength;
        return content[..length];
    }

    /// <summary>Reads the model digest from Ollama and checks it against the stored vectors' digest, if any.</summary>
    private async Task<(string? Digest, LabError? Error)> CheckDigestAsync(string? storedDigest, CancellationToken cancellationToken)
    {
        var digestResult = await ollama.GetModelDigestAsync(cancellationToken);
        if (digestResult.ErrorCode is { } digestError) return (null, OllamaError(digestError));

        if (storedDigest is not null && storedDigest != digestResult.Digest)
        {
            return (null, new LabError(HybridSearchErrorCodes.EmbeddingModelChanged, Parameters: new Dictionary<string, object>
            {
                ["storedDigest"] = storedDigest[..Math.Min(12, storedDigest.Length)],
                ["currentDigest"] = digestResult.Digest![..Math.Min(12, digestResult.Digest!.Length)],
            }));
        }

        return (digestResult.Digest, null);
    }

    private LabError OllamaError(string code) => code == HybridSearchErrorCodes.ModelNotAvailable
        ? new LabError(code, Parameters: new Dictionary<string, object> { ["model"] = options.Value.Model })
        : new LabError(code);

    private async Task InsertAsync(
        NpgsqlConnection connection, CorpusRecord record, Corpus corpus, float[] embedding, string digest, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            $"""
            INSERT INTO {HybridSearchDbContext.Schema}.{HybridSearchDbContext.PassagesTable}
                (source_id, article_id, title, source_url, language, theme, paragraph_index, dataset_source, dataset_snapshot,
                 dataset_revision, corpus_sha256, content, embedding, model_tag, model_digest, embedding_profile)
            VALUES (@sourceId, @articleId, @title, @url, @language, @theme, @paragraphIndex, @dataset, @snapshot,
                    @revision, @corpusSha, @content, @embedding, @model, @digest, @profile)
            ON CONFLICT (source_id) DO NOTHING
            """, connection);
        command.Parameters.AddWithValue("sourceId", record.Id);
        command.Parameters.AddWithValue("articleId", record.ArticleId);
        command.Parameters.AddWithValue("title", record.Title);
        command.Parameters.AddWithValue("url", record.SourceUrl);
        command.Parameters.AddWithValue("language", record.Language);
        command.Parameters.AddWithValue("theme", record.Theme);
        command.Parameters.AddWithValue("paragraphIndex", record.ParagraphIndex);
        command.Parameters.AddWithValue("dataset", corpus.Source);
        command.Parameters.AddWithValue("snapshot", corpus.Snapshot);
        // The passage's own revision (decision of 2026-12-09); the manifest's "revision" identifies the whole selection.
        command.Parameters.AddWithValue("revision", record.RevisionId);
        command.Parameters.AddWithValue("corpusSha", corpus.Sha256);
        command.Parameters.AddWithValue("content", record.Text);
        command.Parameters.AddWithValue("embedding", new Vector(embedding));
        command.Parameters.AddWithValue("model", options.Value.Model);
        command.Parameters.AddWithValue("digest", digest);
        command.Parameters.AddWithValue("profile", HybridSearchOllamaClient.DocumentProfile);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
