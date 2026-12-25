using AiEngineeringLab.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Npgsql;

namespace AiEngineeringLab.Infrastructure.PostgreSql.VectorSearch;

/// <summary>The lab's PostgreSQL data source, with pgvector's type mapping. Creating it does not connect.</summary>
public sealed class VectorSearchDataSource(IOptions<VectorSearchOptions> options) : IAsyncDisposable
{
    public NpgsqlDataSource DataSource { get; } = PgvectorDatabase.CreateDataSource(options.Value.ConnectionString);

    public ValueTask DisposeAsync() => DataSource.DisposeAsync();
}
