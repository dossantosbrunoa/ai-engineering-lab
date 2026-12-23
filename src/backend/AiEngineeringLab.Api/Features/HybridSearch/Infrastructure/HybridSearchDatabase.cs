using Microsoft.EntityFrameworkCore;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;

/// <summary>
/// Operations on this lab's database schema as a whole, not on one table: whether the database can be reached, whether
/// this lab's EF Core migrations are applied, and applying them.
/// </summary>
public sealed class HybridSearchDatabase(HybridSearchDbContext context, HybridSearchDataSource database)
{
    /// <summary>Throws <see cref="DatabaseUnavailableException"/> when the database cannot be reached.</summary>
    public Task EnsureReachableAsync(CancellationToken cancellationToken) => database.EnsureReachableAsync(cancellationToken);

    /// <summary>Applies this lab's pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await database.EnsureReachableAsync(cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);
        // The vector type may have been created by the migration; connections opened before it must learn about it.
        await database.DataSource.ReloadTypesAsync(cancellationToken);
    }

    /// <summary>True when every migration of this lab is applied, after a reachability check.</summary>
    public async Task<bool> IsPreparedAsync(CancellationToken cancellationToken)
    {
        await database.EnsureReachableAsync(cancellationToken);
        return !(await context.Database.GetPendingMigrationsAsync(cancellationToken)).Any();
    }
}
