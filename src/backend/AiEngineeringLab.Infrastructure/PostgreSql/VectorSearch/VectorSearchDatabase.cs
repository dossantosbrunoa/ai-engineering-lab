using System.Net.Sockets;
using AiEngineeringLab.Application.Database;
using AiEngineeringLab.Application.UseCases.VectorSearch;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AiEngineeringLab.Infrastructure.PostgreSql.VectorSearch;

/// <summary>
/// Operations on the lab database as a whole, not on one table: whether it can be reached, whether its EF Core
/// migrations are applied, applying them, and the installed pgvector version.
/// </summary>
public sealed class VectorSearchDatabase(VectorSearchDbContext context, VectorSearchDataSource database) : IVectorSearchDatabase
{
    /// <summary>
    /// Opens and closes one connection. Any failure here means the database cannot be reached, even when it shows up
    /// as a timeout (on Windows a refused connection ends with the connection timeout), so it is not confused with a
    /// slow query (DATABASE_TIMEOUT).
    /// Throws <see cref="DatabaseUnavailableException"/>.
    /// </summary>
    public async Task EnsureReachableAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await database.DataSource.OpenConnectionAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException or SocketException)
        {
            throw new DatabaseUnavailableException(exception);
        }
    }

    /// <summary>Applies pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await EnsureReachableAsync(cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);
        // The vector type was created by the migration; connections opened before it must learn about it.
        await database.DataSource.ReloadTypesAsync(cancellationToken);
    }

    /// <summary>True when every migration is applied, after a reachability check.</summary>
    public async Task<bool> IsPreparedAsync(CancellationToken cancellationToken)
    {
        await EnsureReachableAsync(cancellationToken);
        return !(await context.Database.GetPendingMigrationsAsync(cancellationToken)).Any();
    }

    public async Task<string?> PgvectorVersionAsync(CancellationToken cancellationToken)
    {
        await using var command = database.DataSource.CreateCommand("SELECT extversion FROM pg_extension WHERE extname = 'vector'");
        return await command.ExecuteScalarAsync(cancellationToken) as string;
    }
}
