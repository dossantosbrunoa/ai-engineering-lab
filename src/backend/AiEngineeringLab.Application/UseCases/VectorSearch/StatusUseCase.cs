using AiEngineeringLab.Application.Database;
using AiEngineeringLab.Domain.VectorSearch;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Application.UseCases.VectorSearch;

/// <summary>
/// What the page needs to know before a search: the state of the database, the corpus, the stored passages, the indexes
/// and the loading. It also prepares the database, which ends with the new status.
/// </summary>
public sealed class StatusUseCase(
    IVectorSearchDatabase database,
    IVectorRecordsRepository records,
    ICorpusReader corpusReader,
    VectorIndexService indexes,
    SeedJob seedJob,
    IOptions<VectorSearchSettings> settings,
    ILogger<StatusUseCase> logger)
{
    /// <summary>The current status. An unreachable or unprepared database is part of the answer, not an error.</summary>
    public async Task<StatusResult> GetAsync(CancellationToken cancellationToken)
    {
        var model = settings.Value.Model;
        var corpusResult = await corpusReader.LoadAsync(cancellationToken);
        var corpus = corpusResult.Corpus;
        var empty = new StatusResult(
            false, false, null, corpusResult, 0, 0, false, model, null,
            [Unbuilt(VectorSearchMethods.Hnsw), Unbuilt(VectorSearchMethods.IvfFlat)], seedJob.Progress);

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

        var targetIds = corpus?.Passages.Select(passage => passage.SourceId).ToArray() ?? [];
        var stored = await records.GetCollectionAsync(cancellationToken);
        // Without a usable corpus, the stored passages cannot be matched to it, so all of them count: a collection that
        // was loaded completely stays searchable after the corpus files are removed or moved (the search does not read them).
        // With a corpus, a passage counts only when both its ID and the corpus it was loaded from match.
        var seedInTarget = corpus is null
            ? stored.SeedCount
            : await records.CountFromCorpusAsync(targetIds, corpus.Sha256, cancellationToken);
        // The same check as the start of a loading (CORPUS_MISMATCH), made here too so the page can say it at once.
        var storedMismatch = corpus is not null && stored.ComesFromAnotherCorpus(corpus.Sha256);

        return new StatusResult(
            true, true, await database.PgvectorVersionAsync(cancellationToken), corpusResult,
            stored.SeedCount, seedInTarget, storedMismatch, model,
            stored.ModelDigest, await indexes.GetStatusAsync(cancellationToken), seedJob.Progress);
    }

    /// <summary>Applies pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task<StatusResult> PrepareDatabaseAsync(CancellationToken cancellationToken)
    {
        await database.MigrateAsync(cancellationToken);
        return await GetAsync(cancellationToken);
    }

    private static IndexStatus Unbuilt(string method) => new(method, false, null, null, null, null, null, null);
}
