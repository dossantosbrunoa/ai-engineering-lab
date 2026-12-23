using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Repositories;

/// <summary>
/// Reads and writes the one-row <c>collection</c> table: which corpus, how many passages and which model the stored
/// collection belongs to. The row is written before the first batch of a loading.
/// </summary>
public sealed class CollectionRepository(HybridSearchDbContext context)
{
    /// <summary>The collection row, or null when no loading has started.</summary>
    public Task<CollectionInfo?> GetAsync(CancellationToken cancellationToken) =>
        context.Collection.AsNoTracking().SingleOrDefaultAsync(cancellationToken);

    /// <summary>The collection row; throws when it is missing, which a started loading never allows.</summary>
    public Task<CollectionInfo> GetRequiredAsync(CancellationToken cancellationToken) =>
        context.Collection.AsNoTracking().SingleAsync(cancellationToken);

    public async Task AddAsync(CollectionInfo info, CancellationToken cancellationToken)
    {
        context.Collection.Add(info);
        await context.SaveChangesAsync(cancellationToken);
    }
}
