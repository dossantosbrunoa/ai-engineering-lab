using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>
/// Stored passages kept in a list. The vector search returns the source IDs a test puts in <see cref="Nearest"/>, in
/// that order, with invented distances.
/// </summary>
public sealed class FakePassagesRepository : IPassagesRepository
{
    public List<(CorpusPassage Passage, string CorpusSha256, string ModelDigest)> Stored { get; } = [];

    /// <summary>Where the calls are recorded, in order.</summary>
    public CallJournal Journal { get; init; } = new();

    public List<int> BatchSizes { get; } = [];

    public IReadOnlyList<string> Nearest { get; set; } = [];

    /// <summary>The number of passages the last vector search asked for.</summary>
    public int? NearestLimit { get; private set; }

    public void Store(IEnumerable<CorpusPassage> passages, string corpusSha256, string digest) =>
        Stored.AddRange(passages.Select((passage, index) => (passage with { Id = Stored.Count + index + 1 }, corpusSha256, digest)));

    public Task<int> CountAsync(CancellationToken cancellationToken) => Task.FromResult(Stored.Count);

    public Task<IReadOnlyCollection<(string CorpusSha256, string ModelDigest)>> OriginsAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyCollection<(string, string)>>([.. Stored.Select(item => (item.CorpusSha256, item.ModelDigest)).Distinct()]);

    public Task<HashSet<string>> SourceIdsAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Stored.Select(item => item.Passage.SourceId).ToHashSet());

    public Task InsertBatchAsync(
        IReadOnlyList<CorpusPassage> batch, string corpusSha256, IReadOnlyList<float[]> embeddings, string digest, CancellationToken cancellationToken)
    {
        Assert.Equal(batch.Count, embeddings.Count);
        BatchSizes.Add(batch.Count);
        Store(batch, corpusSha256, digest);
        return Task.CompletedTask;
    }

    public async Task<List<CorpusPassage>> ReadAllAsync(CancellationToken cancellationToken)
    {
        await Journal.RecordAsync("read all");
        return Stored.Select(item => item.Passage).OrderBy(passage => passage.SourceId, StringComparer.Ordinal).ToList();
    }

    public async Task<List<NearestPassageResult>> NearestAsync(float[] query, int limit, CancellationToken cancellationToken)
    {
        await Journal.RecordAsync("nearest");
        NearestLimit = limit;
        return Nearest.Take(limit)
            .Select((id, index) => new NearestPassageResult(Stored.Single(item => item.Passage.SourceId == id).Passage, (index + 1) * 0.1)).ToList();
    }
}
