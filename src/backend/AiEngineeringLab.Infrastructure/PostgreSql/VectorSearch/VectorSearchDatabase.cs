using AiEngineeringLab.Application.Database;
using AiEngineeringLab.Application.UseCases.VectorSearch;

namespace AiEngineeringLab.Infrastructure.PostgreSql.VectorSearch;

/// <summary>
/// Operations on the lab database as a whole, not on one table: whether it can be reached, whether its EF Core
/// migrations are applied, applying them, and the installed pgvector version.
/// </summary>
public sealed class VectorSearchDatabase(VectorSearchDbContext context, VectorSearchDataSource database) : IVectorSearchDatabase
{
    /// <summary>Throws <see cref="DatabaseUnavailableException"/> when no connection can be opened.</summary>
    public Task EnsureReachableAsync(CancellationToken cancellationToken) =>
        PgvectorDatabase.EnsureReachableAsync(database.DataSource, cancellationToken);

    /// <summary>Applies pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public Task MigrateAsync(CancellationToken cancellationToken) =>
        PgvectorDatabase.MigrateAsync(context, database.DataSource, cancellationToken);

    /// <summary>True when every migration is applied, after a reachability check.</summary>
    public Task<bool> IsPreparedAsync(CancellationToken cancellationToken) =>
        PgvectorDatabase.IsPreparedAsync(context, database.DataSource, cancellationToken);

    public async Task<string?> PgvectorVersionAsync(CancellationToken cancellationToken)
    {
        await using var command = database.DataSource.CreateCommand("SELECT extversion FROM pg_extension WHERE extname = 'vector'");
        return await command.ExecuteScalarAsync(cancellationToken) as string;
    }
}
