using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;

/// <summary>The stored passages: their counts and checks, the loading of a batch and the nearest-neighbor search.</summary>
public interface IVectorRecordsRepository
{
    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>The stored records as a whole: how many, from which corpora and from which model.</summary>
    Task<StoredCollection> GetCollectionAsync(CancellationToken cancellationToken);

    /// <summary>How many stored passages have one of these IDs and were loaded from this corpus.</summary>
    Task<int> CountFromCorpusAsync(string[] ids, string corpusSha256, CancellationToken cancellationToken);

    /// <summary>Which of these source IDs are stored.</summary>
    Task<HashSet<string>> StoredSourceIdsAsync(string[] ids, CancellationToken cancellationToken);

    /// <summary>
    /// Stores one batch of passages and their embeddings in one transaction; a passage already stored is skipped. With
    /// <paramref name="dropIndexesFirst"/>, both vector indexes are dropped, only if the batch is stored.
    /// </summary>
    Task InsertBatchAsync(
        IReadOnlyList<CorpusPassage> batch, string corpusSha256, IReadOnlyList<float[]> embeddings, string digest, bool dropIndexesFirst,
        CancellationToken cancellationToken);

    /// <summary>
    /// Runs one search once untimed and then <paramref name="timedRuns"/> timed times.
    /// <paramref name="efSearch"/> applies only to HNSW and <paramref name="probes"/> only to IVFFlat.
    /// </summary>
    Task<SearchRun> SearchAsync(
        string method, float[] query, int limit, int timedRuns, int efSearch, int probes, CancellationToken cancellationToken);
}
