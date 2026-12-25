using System.Net.Sockets;
using AiEngineeringLab.Application.Database;
using AiEngineeringLab.Application.UseCases.HybridSearch;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AiEngineeringLab.Infrastructure.PostgreSql.HybridSearch;

/// <summary>
/// Operations on this lab's database schema as a whole, not on one table: whether the database can be reached, whether
/// this lab's EF Core migrations are applied, and applying them.
/// </summary>
public sealed class HybridSearchDatabase(HybridSearchDbContext context, HybridSearchDataSource database) : IHybridSearchDatabase
{
    /// <summary>
    /// Opens and closes one connection. Any failure here means the database cannot be reached, even when it shows up
    /// as a timeout, so it is not confused with a slow query (DATABASE_TIMEOUT).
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

    /// <summary>Applies this lab's pending EF Core migrations. Runs only when the learner presses "Prepare database" (ADR-008).</summary>
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await EnsureReachableAsync(cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);
        // The vector type may have been created by the migration; connections opened before it must learn about it.
        await database.DataSource.ReloadTypesAsync(cancellationToken);
    }

    /// <summary>True when every migration of this lab is applied, after a reachability check.</summary>
    public async Task<bool> IsPreparedAsync(CancellationToken cancellationToken)
    {
        await EnsureReachableAsync(cancellationToken);
        return !(await context.Database.GetPendingMigrationsAsync(cancellationToken)).Any();
    }
}
