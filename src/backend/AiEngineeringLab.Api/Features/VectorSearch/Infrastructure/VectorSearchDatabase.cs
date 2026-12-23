using Microsoft.EntityFrameworkCore;

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;

/// <summary>
/// Operations on the lab database as a whole, not on one table: whether it can be reached, whether its EF Core
/// migrations are applied, applying them, and the installed pgvector version.
/// </summary>
public sealed class VectorSearchDatabase(VectorSearchDbContext context, VectorSearchDataSource database)
{
    /// <summary>Throws <see cref="DatabaseUnavailableException"/> when the database cannot be reached.</summary>
    public Task EnsureReachableAsync(CancellationToken cancellationToken) => database.EnsureReachableAsync(cancellationToken);

    /// <summary>Applies pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await database.EnsureReachableAsync(cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);
        // The vector type was created by the migration; connections opened before it must learn about it.
        await database.DataSource.ReloadTypesAsync(cancellationToken);
    }

    /// <summary>True when every migration is applied, after a reachability check.</summary>
    public async Task<bool> IsPreparedAsync(CancellationToken cancellationToken)
    {
        await database.EnsureReachableAsync(cancellationToken);
        return !(await context.Database.GetPendingMigrationsAsync(cancellationToken)).Any();
    }

    public async Task<string?> PgvectorVersionAsync(CancellationToken cancellationToken)
    {
        await using var command = database.DataSource.CreateCommand("SELECT extversion FROM pg_extension WHERE extname = 'vector'");
        return await command.ExecuteScalarAsync(cancellationToken) as string;
    }
}
