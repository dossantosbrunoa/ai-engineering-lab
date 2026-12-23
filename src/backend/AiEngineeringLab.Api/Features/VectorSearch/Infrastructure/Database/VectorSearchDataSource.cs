using Microsoft.Extensions.Options;
using Npgsql;

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;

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
}
