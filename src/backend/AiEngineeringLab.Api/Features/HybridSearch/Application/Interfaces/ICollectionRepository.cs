using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;

/// <summary>The record of the stored collection: which corpus, how many passages and which model it belongs to.</summary>
public interface ICollectionRepository
{
    /// <summary>The recorded collection, or null when no loading has started.</summary>
    Task<CollectionResult?> GetAsync(CancellationToken cancellationToken);

    /// <summary>Records the collection. Called once, before the first batch of a loading.</summary>
    Task AddAsync(
        string corpusSha256, int expectedCount, string modelTag, string modelDigest, string embeddingProfile, CancellationToken cancellationToken);
}
