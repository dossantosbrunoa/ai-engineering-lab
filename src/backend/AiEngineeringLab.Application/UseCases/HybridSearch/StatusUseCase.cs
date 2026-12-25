using AiEngineeringLab.Application.Database;
using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Domain.HybridSearch;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>
/// What the page needs to know before a search: the state of the database, the corpus, the stored collection, the example
/// searches and the loading. It also prepares the database, which ends with the new status.
/// </summary>
public sealed class StatusUseCase(
    IHybridSearchDatabase database,
    CollectionService collection,
    ICorpusReader corpusReader,
    IExampleSearchesReader exampleSearches,
    UsableExamplesService usableExamples,
    SeedJob seedJob,
    IOptions<HybridRetrievalSettings> settings,
    ILogger<StatusUseCase> logger)
{
    /// <summary>The current status. An unreachable or unprepared database is part of the answer, not an error.</summary>
    public async Task<StatusResult> GetAsync(CancellationToken cancellationToken)
    {
        var model = settings.Value.Model;
        var corpusResult = await corpusReader.LoadAsync(cancellationToken);
        var corpus = corpusResult.Corpus;
        var examples = await exampleSearches.LoadAsync(cancellationToken);
        var empty = new StatusResult(
            false, false, corpusResult, null, false, model, seedJob.Progress, [],
            examples.Unavailable ?? ExampleSearchSet.CollectionNotReady);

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
        var (usable, unavailable) = await usableExamples.GetAsync(examples, stored, cancellationToken);
        var mismatch = corpus is not null && stored.ComesFromAnotherCorpus(corpus.Sha256);
        return new StatusResult(
            true, true, corpusResult, stored, mismatch, model, seedJob.Progress, usable, unavailable);
    }

    /// <summary>Applies the pending EF Core migrations of the collection. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task<StatusResult> PrepareDatabaseAsync(CancellationToken cancellationToken)
    {
        await database.MigrateAsync(cancellationToken);
        return await GetAsync(cancellationToken);
    }
}
