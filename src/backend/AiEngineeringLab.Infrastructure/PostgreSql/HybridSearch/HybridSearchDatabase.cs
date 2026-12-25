using AiEngineeringLab.Application.Database;
using AiEngineeringLab.Application.HybridRetrieval;

namespace AiEngineeringLab.Infrastructure.PostgreSql.HybridSearch;

/// <summary>
/// Operations on this lab's database schema as a whole, not on one table: whether the database can be reached, whether
/// this lab's EF Core migrations are applied, and applying them.
/// </summary>
public sealed class HybridSearchDatabase(HybridSearchDbContext context, HybridSearchDataSource database) : IHybridSearchDatabase
{
    /// <summary>Throws <see cref="DatabaseUnavailableException"/> when no connection can be opened.</summary>
    public Task EnsureReachableAsync(CancellationToken cancellationToken) =>
        PgvectorDatabase.EnsureReachableAsync(database.DataSource, cancellationToken);

    /// <summary>Applies this lab's pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public Task MigrateAsync(CancellationToken cancellationToken) =>
        PgvectorDatabase.MigrateAsync(context, database.DataSource, cancellationToken);

    /// <summary>True when every migration of this lab is applied, after a reachability check.</summary>
    public Task<bool> IsPreparedAsync(CancellationToken cancellationToken) =>
        PgvectorDatabase.IsPreparedAsync(context, database.DataSource, cancellationToken);
}
