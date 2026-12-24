using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

/// <summary>
/// Stored passages kept in a list. Dropping the indexes empties <paramref name="indexes"/>, as the real transaction
/// does. The searches return the runs a test puts in <see cref="Runs"/>; no distance is calculated.
/// </summary>
public sealed class FakeVectorRecordsRepository(FakeVectorIndexBuildsRepository indexes) : IVectorRecordsRepository
{
    public List<(string SourceId, string CorpusSha256)> Stored { get; } = [];

    public string? ModelDigest { get; set; }

    /// <summary>The size of each stored batch and whether it dropped the indexes first.</summary>
    public List<(int Size, bool DroppedIndexes)> Batches { get; } = [];

    /// <summary>What a search with each method finds.</summary>
    public Dictionary<string, SearchRun> Runs { get; } = [];

    public List<(string Method, int Limit, int TimedRuns, int EfSearch, int Probes)> Searches { get; } = [];

    public void Store(Corpus corpus, int count, string digest, string? corpusSha256 = null)
    {
        Stored.AddRange(corpus.Passages.Take(count).Select(passage => (passage.SourceId, corpusSha256 ?? corpus.Sha256)));
        ModelDigest = digest;
    }

    public Task<int> CountAsync(CancellationToken cancellationToken) => Task.FromResult(Stored.Count);

    public Task<StoredCollection> GetCollectionAsync(CancellationToken cancellationToken) => Task.FromResult(
        new StoredCollection(Stored.Count, Stored.Count, [.. Stored.Select(item => item.CorpusSha256).Distinct()], ModelDigest));

    public Task<int> CountFromCorpusAsync(string[] ids, string corpusSha256, CancellationToken cancellationToken) =>
        Task.FromResult(Stored.Count(item => ids.Contains(item.SourceId) && item.CorpusSha256 == corpusSha256));

    public Task<HashSet<string>> StoredSourceIdsAsync(string[] ids, CancellationToken cancellationToken) =>
        Task.FromResult(Stored.Select(item => item.SourceId).Where(ids.Contains).ToHashSet());

    public Task InsertBatchAsync(
        IReadOnlyList<CorpusPassage> batch, string corpusSha256, IReadOnlyList<float[]> embeddings, string digest, bool dropIndexesFirst,
        CancellationToken cancellationToken)
    {
        Assert.Equal(batch.Count, embeddings.Count);
        if (dropIndexesFirst) indexes.Indexes.Clear();
        Batches.Add((batch.Count, dropIndexesFirst));
        Stored.AddRange(batch.Select(passage => (passage.SourceId, corpusSha256)));
        ModelDigest = digest;
        return Task.CompletedTask;
    }

    public Task<SearchRun> SearchAsync(
        string method, float[] query, int limit, int timedRuns, int efSearch, int probes, CancellationToken cancellationToken)
    {
        Searches.Add((method, limit, timedRuns, efSearch, probes));
        return Task.FromResult(Runs[method]);
    }
}
