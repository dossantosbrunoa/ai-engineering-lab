using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;

namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>The record of the stored collection, kept in memory. Like the real table, it accepts only one.</summary>
public sealed class FakeCollectionRepository : ICollectionRepository
{
    public CollectionResult? Recorded { get; set; }

    public Task<CollectionResult?> GetAsync(CancellationToken cancellationToken) => Task.FromResult(Recorded);

    public Task AddAsync(
        string corpusSha256, int expectedCount, string modelTag, string modelDigest, string embeddingProfile, CancellationToken cancellationToken)
    {
        Assert.Null(Recorded);
        Recorded = new CollectionResult(corpusSha256, expectedCount, modelTag, modelDigest, embeddingProfile);
        return Task.CompletedTask;
    }
}
