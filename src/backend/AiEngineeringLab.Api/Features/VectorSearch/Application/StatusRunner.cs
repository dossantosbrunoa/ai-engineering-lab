using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Endpoints;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Files;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application;

/// <summary>
/// What the page needs to know before a search: the state of the database, the corpus, the stored passages, the indexes
/// and the loading. It also prepares the database, which ends with the new status.
/// </summary>
public sealed class StatusRunner(
    VectorSearchDatabase database,
    VectorRecordsRepository records,
    CorpusReader corpusReader,
    IndexRunner indexes,
    SeedJob seedJob,
    IOptions<VectorSearchOptions> options,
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

        if (!await database.IsPreparedAsync(cancellationToken)) return empty with { DatabaseReachable = true };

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
            await records.StoredDigestAsync(cancellationToken), await indexes.GetStatusAsync(cancellationToken), seedJob.Progress);
    }

    /// <summary>Applies pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task<StatusResponse> PrepareDatabaseAsync(CancellationToken cancellationToken)
    {
        await database.MigrateAsync(cancellationToken);
        return await GetAsync(cancellationToken);
    }

    private static IndexStatus Unbuilt(string method) => new(method, false, null, null, null, null, null, null);
}
