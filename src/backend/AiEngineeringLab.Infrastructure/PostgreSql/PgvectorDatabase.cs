using System.Net.Sockets;
using AiEngineeringLab.Application.Database;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AiEngineeringLab.Infrastructure.PostgreSql;

/// <summary>
/// The operations on a PostgreSQL database with pgvector that do not depend on its tables. Each schema has its own
/// data source, <c>DbContext</c> and migration history, and calls these methods with them.
/// </summary>
public static class PgvectorDatabase
{
    /// <summary>A data source with pgvector's type mapping. Creating it does not connect.</summary>
    public static NpgsqlDataSource CreateDataSource(string connectionString)
    {
        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.UseVector();
        return builder.Build();
    }

    /// <summary>
    /// Opens and closes one connection. Any failure here means the database cannot be reached, even when it shows up
    /// as a timeout (on Windows a refused connection ends with the connection timeout), so it is not confused with a
    /// slow query (DATABASE_TIMEOUT).
    /// Throws <see cref="DatabaseUnavailableException"/>.
    /// </summary>
    public static async Task EnsureReachableAsync(NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException or SocketException)
        {
            throw new DatabaseUnavailableException(exception);
        }
    }

    /// <summary>Applies the pending EF Core migrations of the context, after a reachability check.</summary>
    public static async Task MigrateAsync(DbContext context, NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        await EnsureReachableAsync(dataSource, cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);
        // The vector type may have been created by the migration; connections opened before it must learn about it.
        await dataSource.ReloadTypesAsync(cancellationToken);
    }

    /// <summary>True when every migration of the context is applied, after a reachability check.</summary>
    public static async Task<bool> IsPreparedAsync(DbContext context, NpgsqlDataSource dataSource, CancellationToken cancellationToken)
    {
        await EnsureReachableAsync(dataSource, cancellationToken);
        return !(await context.Database.GetPendingMigrationsAsync(cancellationToken)).Any();
    }
}
