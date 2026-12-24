using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Repositories;

/// <summary>
/// Reads and writes the one-row <c>collection</c> table: which corpus, how many passages and which model the stored
/// collection belongs to. The row is written before the first batch of a loading.
/// </summary>
public sealed class CollectionRepository(HybridSearchDbContext context) : ICollectionRepository
{
    /// <summary>The collection row, or null when no loading has started.</summary>
    public async Task<CollectionResult?> GetAsync(CancellationToken cancellationToken) =>
        await context.Collection.AsNoTracking().SingleOrDefaultAsync(cancellationToken) is { } row
            ? new CollectionResult(row.CorpusSha256, row.ExpectedCount, row.ModelTag, row.ModelDigest, row.EmbeddingProfile)
            : null;

    public async Task AddAsync(
        string corpusSha256, int expectedCount, string modelTag, string modelDigest, string embeddingProfile, CancellationToken cancellationToken)
    {
        context.Collection.Add(new CollectionInfo
        {
            Id = 1, CorpusSha256 = corpusSha256, ExpectedCount = expectedCount, ModelTag = modelTag,
            ModelDigest = modelDigest, EmbeddingProfile = embeddingProfile,
        });
        await context.SaveChangesAsync(cancellationToken);
    }
}
