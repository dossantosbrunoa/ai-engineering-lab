using AiEngineeringLab.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Npgsql;

namespace AiEngineeringLab.Infrastructure.PostgreSql.HybridSearch;

/// <summary>This lab's PostgreSQL data source, with pgvector's type mapping. Creating it does not connect.</summary>
public sealed class HybridSearchDataSource(IOptions<HybridSearchOptions> options) : IAsyncDisposable
{
    public NpgsqlDataSource DataSource { get; } = Create(options.Value.ConnectionString);

    private static NpgsqlDataSource Create(string connectionString)
    {
        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.UseVector();
        return builder.Build();
    }

    public ValueTask DisposeAsync() => DataSource.DisposeAsync();
}
