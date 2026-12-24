using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;

/// <summary>The HNSW and IVFFlat indexes and the record of each build. The dictionaries have the method as their key.</summary>
public interface IVectorIndexBuildsRepository
{
    /// <summary>
    /// Replaces one index with a new one for <paramref name="records"/> records and records its settings and time. A
    /// failed build keeps the previous index.
    /// </summary>
    Task BuildAsync(string method, int records, TimeSpan commandTimeout, CancellationToken cancellationToken);

    /// <summary>The size in bytes of each vector index that exists, by method.</summary>
    Task<IReadOnlyDictionary<string, long>> ExistingIndexSizesAsync(CancellationToken cancellationToken);

    /// <summary>The last successful build of each method, by method.</summary>
    Task<IReadOnlyDictionary<string, IndexBuildResult>> BuildsAsync(CancellationToken cancellationToken);
}
