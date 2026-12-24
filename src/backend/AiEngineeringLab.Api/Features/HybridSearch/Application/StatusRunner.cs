using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Api.Features.HybridSearch.Endpoints;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application;

/// <summary>
/// What the page needs to know before a search: the state of the database, the corpus, the stored collection, the example
/// searches and the loading. It also prepares the database, which ends with the new status.
/// </summary>
public sealed class StatusRunner(
    HybridSearchDatabase database,
    PassagesRepository passages,
    CollectionRunner collection,
    CorpusReader corpusReader,
    ExampleSearchesReader exampleSearches,
    SeedJob seedJob,
    IOptions<HybridSearchOptions> options,
    ILogger<StatusRunner> logger)
{
    /// <summary>The current status. An unreachable or unprepared database is part of the answer, not an error.</summary>
    public async Task<StatusResponse> GetAsync(CancellationToken cancellationToken)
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

        if (!await database.IsPreparedAsync(cancellationToken)) return empty with { DatabaseReachable = true };

        var stored = await collection.GetStoredAsync(cancellationToken);
        var info = stored.Info;
        var (summaries, unavailable) = await collection.GetUsableExamplesAsync(examples, stored, cancellationToken);
        var mismatch = corpus is not null &&
            CollectionRules.ComesFromAnotherCorpus(info?.CorpusSha256, await passages.CorporaAsync(cancellationToken), corpus.Sha256);
        return new StatusResponse(
            true, true, corpusStatus,
            new CollectionStatus(info?.ExpectedCount, stored.StoredCount, info?.CorpusSha256, info?.ModelTag, info?.ModelDigest, info?.EmbeddingProfile),
            mismatch, settings.Model, EmbeddingFormats.DocumentProfile, seedJob.Progress, summaries, unavailable);
    }

    /// <summary>Applies this lab's pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task<StatusResponse> PrepareDatabaseAsync(CancellationToken cancellationToken)
    {
        await database.MigrateAsync(cancellationToken);
        return await GetAsync(cancellationToken);
    }
}
