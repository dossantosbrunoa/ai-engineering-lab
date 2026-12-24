using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

/// <summary>The indexes that exist and the record of each build, kept in memory. The sizes and times are invented.</summary>
public sealed class FakeVectorIndexBuildsRepository : IVectorIndexBuildsRepository
{
    public const long SizeBytes = 8192;
    public const double Milliseconds = 12.5;

    /// <summary>The methods whose index exists.</summary>
    public HashSet<string> Indexes { get; } = [];

    /// <summary>The last recorded build of each method. It stays when the index is dropped, as in the real table.</summary>
    public Dictionary<string, VectorIndex> Recorded { get; } = [];

    public List<(string Method, int Records, TimeSpan CommandTimeout)> Builds { get; } = [];

    /// <summary>An index that exists and its recorded build.</summary>
    public void Add(VectorIndex index)
    {
        Indexes.Add(index.Method);
        Recorded[index.Method] = index;
    }

    public Task BuildAsync(string method, int records, TimeSpan commandTimeout, CancellationToken cancellationToken)
    {
        Builds.Add((method, records, commandTimeout));
        Add(VectorIndex.For(method, records));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyDictionary<string, long>> ExistingIndexSizesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, long>>(Indexes.ToDictionary(method => method, _ => SizeBytes));

    public Task<IReadOnlyDictionary<string, IndexBuildResult>> BuildsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, IndexBuildResult>>(
            Recorded.ToDictionary(item => item.Key, item => new IndexBuildResult(item.Value, Milliseconds)));
}
