using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Endpoints;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Files;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Files.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Ollama;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Ollama.Results;
using AiEngineeringLab.Api.Http;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application;

/// <summary>A result, or the stable error to send back.</summary>
public sealed record Outcome<T>(T? Value, LabError? Error) where T : class
{
    public static Outcome<T> Success(T value) => new(value, null);

    public static Outcome<T> Failure(string code, string? field = null, Dictionary<string, object>? parameters = null) =>
        new(null, new LabError(code, field, parameters));
}

/// <summary>
/// What the background loading has to do: the passages of the target that are not stored yet, in corpus order, and
/// how many are stored already.
/// </summary>
public sealed record SeedPlan(int TargetSize, Corpus Corpus, IReadOnlyList<CorpusRecord> Missing, int Stored);

/// <summary>
/// The rules for storing the passages and their embeddings: database preparation, status, the checks before loading
/// and the loading from the local corpus in batches. It also embeds the learner's search text with the same model,
/// which is never stored. The SQL is in <see cref="VectorRecordsRepository"/> and <see cref="VectorSearchDatabase"/>.
/// </summary>
public sealed class VectorCollection(
    VectorSearchDatabase database,
    VectorRecordsRepository records,
    CorpusReader corpusReader,
    VectorSearchOllamaClient ollama,
    VectorIndexes indexes,
    SeedJob seedJob,
    IOptions<VectorSearchOptions> options,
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
        var empty = new StatusResponse(
            false, false, null, corpusStatus, 0, 0, false, settings.Model,
            EmbeddingFormats.DocumentProfile, null, [Unbuilt(VectorSearchMethods.Hnsw), Unbuilt(VectorSearchMethods.IvfFlat)],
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

        var targetIds = corpus?.Records.Select(record => record.Id).ToArray() ?? [];
        var seedRecords = await records.CountSeedAsync(cancellationToken);
        // Without a usable corpus, the stored passages cannot be matched to it, so all of them count: a collection that
        // was loaded completely stays searchable after the corpus files are removed or moved (the search does not read them).
        // With a corpus, a passage counts only when both its ID and the corpus it was loaded from match.
        var seedInTarget = corpus is null
            ? seedRecords
            : await records.CountFromCorpusAsync(targetIds, corpus.Sha256, cancellationToken);
        // The same check as the start of a loading (CORPUS_MISMATCH), made here too so the page can say it at once.
        var storedMismatch = corpus is not null && await records.HasSeedFromAnotherCorpusAsync(corpus.Sha256, cancellationToken);

        return new StatusResponse(
            true, true, await database.PgvectorVersionAsync(cancellationToken), corpusStatus,
            seedRecords, seedInTarget, storedMismatch, settings.Model, EmbeddingFormats.DocumentProfile,
            await records.StoredDigestAsync(cancellationToken), await indexes.StatusAsync(cancellationToken), seedJob.Progress);
    }

    /// <summary>Applies pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task<StatusResponse> PrepareAsync(CancellationToken cancellationToken)
    {
        await database.MigrateAsync(cancellationToken);
        return await StatusAsync(cancellationToken);
    }

    /// <summary>True when every migration is applied. Every data operation starts here, after a reachability check.</summary>
    public Task<bool> IsPreparedAsync(CancellationToken cancellationToken) => database.IsPreparedAsync(cancellationToken);

    /// <summary>
    /// The checks made before the background loading starts, inside the learner's request, so a problem is reported at
    /// once: the database is prepared, the corpus is valid, the stored passages come from the same corpus and the same
    /// model. The target is every passage of the corpus. Returns those not stored yet, in corpus order.
    /// </summary>
    public async Task<Outcome<SeedPlan>> PrepareSeedAsync(CancellationToken cancellationToken)
    {
        if (!await IsPreparedAsync(cancellationToken)) return Outcome<SeedPlan>.Failure(VectorSearchErrorCodes.DatabaseNotPrepared);

        var corpusResult = await corpusReader.LoadAsync(cancellationToken);
        if (corpusResult.Corpus is not { } corpus) return CorpusFailure<SeedPlan>(corpusResult);

        var storedCorpora = await records.SeedCorporaAsync(cancellationToken);
        if (storedCorpora.Any(sha => sha != corpus.Sha256)) return Outcome<SeedPlan>.Failure(VectorSearchErrorCodes.CorpusMismatch);

        var (_, digestError) = await CheckDigestAsync(cancellationToken);
        if (digestError is not null) return new(null, digestError);

        var target = corpus.Records;
        var stored = await records.StoredSourceIdsAsync([.. target.Select(record => record.Id)], cancellationToken);
        var missing = target.Where(record => !stored.Contains(record.Id)).ToList();
        return Outcome<SeedPlan>.Success(new SeedPlan(target.Count, corpus, missing, target.Count - missing.Count));
    }

    /// <summary>
    /// The background loading (<see cref="SeedJob"/>): embeds the missing passages in batches of
    /// <see cref="VectorSearchOptions.SeedBatchSize"/> and stores each batch in one transaction
    /// (<see cref="VectorRecordsRepository.InsertBatchAsync"/>), then builds every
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

            // The indexes are dropped in the transaction of the first batch, so only if that batch is stored.
            await records.InsertBatchAsync(batch, plan.Corpus, embeddings!, digest!, dropIndexesFirst: !indexesDropped, cancellationToken);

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

    public static string TextStart(string content) =>
        content.Length <= VectorSearchLimits.TextStartLength ? content : content[..VectorSearchLimits.TextStartLength];

    /// <summary>Reads the model digest from Ollama and checks it against the stored vectors.</summary>
    private async Task<(string? Digest, LabError? Error)> CheckDigestAsync(CancellationToken cancellationToken)
    {
        var digestResult = await ollama.GetModelDigestAsync(cancellationToken);
        if (digestResult.ErrorCode is { } digestError) return (null, OllamaError(digestError));

        var storedDigest = await records.StoredDigestAsync(cancellationToken);
        if (storedDigest is not null && storedDigest != digestResult.Digest)
        {
            return (null, new LabError(VectorSearchErrorCodes.EmbeddingModelChanged, Parameters: new Dictionary<string, object>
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

    private LabError OllamaError(string code) => code == VectorSearchErrorCodes.ModelNotAvailable
        ? new LabError(code, Parameters: new Dictionary<string, object> { ["model"] = options.Value.Model })
        : new LabError(code);

    private static Outcome<T> CorpusFailure<T>(CorpusLoadResult result) where T : class =>
        result.Reason is { } reason
            ? Outcome<T>.Failure(result.ErrorCode!, parameters: new() { ["reason"] = reason })
            : Outcome<T>.Failure(result.ErrorCode!);

    private static IndexStatus Unbuilt(string method) => new(method, false, null, null, null, null, null, null);
}
