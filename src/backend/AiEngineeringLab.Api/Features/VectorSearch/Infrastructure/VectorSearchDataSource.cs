using Microsoft.Extensions.Options;
using Npgsql;

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;

/// <summary>The lab's PostgreSQL data source, with pgvector's type mapping. Creating it does not connect.</summary>
public sealed class VectorSearchDataSource(IOptions<VectorSearchOptions> options) : IAsyncDisposable
{
    public NpgsqlDataSource DataSource { get; } = Create(options.Value.ConnectionString);

    private static NpgsqlDataSource Create(string connectionString)
    {
        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.UseVector();
        return builder.Build();
    }

    public ValueTask DisposeAsync() => DataSource.DisposeAsync();

    /// <summary>
    /// Opens and closes one connection. Any failure here means the database cannot be reached, even when it shows up
    /// as a timeout (on Windows a refused connection ends with the connection timeout), so it is not confused with a
    /// slow query (DATABASE_TIMEOUT).
    /// </summary>
    public async Task EnsureReachableAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await DataSource.OpenConnectionAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException or System.Net.Sockets.SocketException)
        {
            throw new DatabaseUnavailableException(exception);
        }
    }
}

/// <summary>The lab database could not be reached (DATABASE_UNAVAILABLE).</summary>
public sealed class DatabaseUnavailableException(Exception inner) : Exception("The lab database could not be reached.", inner);
