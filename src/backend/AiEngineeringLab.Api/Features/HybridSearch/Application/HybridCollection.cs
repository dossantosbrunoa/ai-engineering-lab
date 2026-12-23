using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Api.Features.HybridSearch.Endpoints;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Entities;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Ollama;
using AiEngineeringLab.Api.Http;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application;

/// <summary>A result, or the stable error to send back.</summary>
public sealed record Outcome<T>(T? Value, LabError? Error) where T : class
{
    public static Outcome<T> Success(T value) => new(value, null);

    public static Outcome<T> Failure(string code, string? field = null, Dictionary<string, object>? parameters = null) =>
        new(null, new LabError(code, field, parameters));
}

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
/// The rules for storing the passages and their embeddings in this lab's schema: database preparation, status, the
/// checks before loading, the loading from the local corpus in batches and which example searches can be offered. It
/// also embeds the learner's search text with the same model; the text is never stored. The SQL is in
/// <see cref="PassagesRepository"/>, <see cref="CollectionRepository"/> and <see cref="HybridSearchDatabase"/>.
/// </summary>
public sealed class HybridCollection(
    HybridSearchDatabase database,
    CollectionRepository collectionRows,
    PassagesRepository passages,
    CorpusReader corpusReader,
    ExampleSearchesReader exampleSearches,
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
            EmbeddingFormats.DocumentProfile, seedJob.Progress, [],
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
            mismatch, settings.Model, EmbeddingFormats.DocumentProfile, seedJob.Progress, summaries, unavailable);
    }

    /// <summary>Applies this lab's pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task<StatusResponse> PrepareAsync(CancellationToken cancellationToken)
    {
        await database.MigrateAsync(cancellationToken);
        return await StatusAsync(cancellationToken);
    }

    /// <summary>True when every migration of this lab is applied. Every data operation starts here, after a reachability check.</summary>
    public Task<bool> IsPreparedAsync(CancellationToken cancellationToken) => database.IsPreparedAsync(cancellationToken);

    /// <summary>The collection row, the stored count and whether every stored row comes from its corpus and model digest.</summary>
    public async Task<StoredCollection> StoredAsync(CancellationToken cancellationToken)
    {
        var info = await collectionRows.GetAsync(cancellationToken);
        var count = await passages.CountAsync(cancellationToken);
        var consistent = info is not null && !await passages.AnyNotFromAsync(info.CorpusSha256, info.ModelDigest, cancellationToken);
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
        var storedCorpora = await passages.CorporaAsync(cancellationToken);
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

        var info = await collectionRows.GetAsync(cancellationToken);
        if (await ComesFromAnotherCorpusAsync(info, corpus, cancellationToken))
        {
            return Outcome<SeedPlan>.Failure(HybridSearchErrorCodes.CorpusMismatch);
        }

        var (digest, digestError) = await CheckDigestAsync(info?.ModelDigest, cancellationToken);
        if (digestError is not null) return new(null, digestError);

        if (info is null)
        {
            await collectionRows.AddAsync(new CollectionInfo
            {
                Id = 1, CorpusSha256 = corpus.Sha256, ExpectedCount = corpus.Records.Count, ModelTag = options.Value.Model,
                ModelDigest = digest!, EmbeddingProfile = EmbeddingFormats.DocumentProfile,
            }, cancellationToken);
        }

        var stored = await passages.SourceIdsAsync(cancellationToken);
        var missing = corpus.Records.Where(record => !stored.Contains(record.Id)).ToList();
        return Outcome<SeedPlan>.Success(new SeedPlan(corpus, missing, corpus.Records.Count - missing.Count));
    }

    /// <summary>
    /// The background loading (<see cref="SeedJob"/>): embeds the missing passages in batches of
    /// <see cref="HybridSearchOptions.SeedBatchSize"/> with the document profile and stores each batch in one
    /// transaction (<see cref="PassagesRepository.InsertBatchAsync"/>). No transaction is held while Ollama works. Inserting the same passage twice is impossible (unique
    /// source ID, ON CONFLICT DO NOTHING), so a repeated or interrupted loading never duplicates rows, and a cancelled
    /// loading keeps every committed batch. Returns the error that stopped it, or null.
    /// </summary>
    public async Task<LabError?> RunSeedAsync(SeedPlan plan, Action<int> onCommitted, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var info = await collectionRows.GetRequiredAsync(cancellationToken);
        var committed = plan.Stored;
        foreach (var batch in plan.Missing.Chunk(settings.SeedBatchSize))
        {
            var (_, digestError) = await CheckDigestAsync(info.ModelDigest, cancellationToken);
            if (digestError is not null) return digestError;

            var result = await ollama.EmbedDocumentsAsync([.. batch.Select(record => record.Text)], cancellationToken, settings.SeedTimeout);
            if (result.ErrorCode is { } embedError) return OllamaError(embedError);

            await passages.InsertBatchAsync(batch, plan.Corpus, result.Embeddings!, info.ModelDigest, cancellationToken);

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
        if (examples.Set is not { } set) return ([], examples.Unavailable);
        if (!stored.Complete) return ([], ExamplesUnavailableReasons.CollectionNotReady);

        var storedIds = await passages.SourceIdsAsync(cancellationToken);
        var problem = CheckExamplesAgainst(set, stored.Info!.CorpusSha256, storedIds);
        return problem is null
            ? ([.. set.Examples.Select(example => new ExampleSummary(example.Id, example.Text, example.Language, example.Category))], null)
            : ([], problem);
    }

    /// <summary>
    /// Checks the example searches against the stored collection: they must have been judged for the stored corpus, and every
    /// judged passage must be stored. Returns null when the examples can be used.
    /// </summary>
    public static string? CheckExamplesAgainst(ExampleSearchSet set, string storedCorpusSha256, IReadOnlySet<string> storedSourceIds)
    {
        if (!string.Equals(set.CorpusSha256, storedCorpusSha256, StringComparison.OrdinalIgnoreCase)) return ExamplesUnavailableReasons.CorpusMismatch;
        return set.Examples.SelectMany(example => example.Judgments).All(judgment => storedSourceIds.Contains(judgment.SourceId))
            ? null
            : ExamplesUnavailableReasons.UnknownPassage;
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
}
