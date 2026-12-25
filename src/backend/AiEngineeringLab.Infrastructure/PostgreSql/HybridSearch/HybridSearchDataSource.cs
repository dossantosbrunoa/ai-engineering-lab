using AiEngineeringLab.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Npgsql;

namespace AiEngineeringLab.Infrastructure.PostgreSql.HybridSearch;

/// <summary>The PostgreSQL data source of the collection, with pgvector's type mapping. Creating it does not connect.</summary>
public sealed class HybridSearchDataSource(IOptions<HybridSearchOptions> options) : IAsyncDisposable
{
    public NpgsqlDataSource DataSource { get; } = PgvectorDatabase.CreateDataSource(options.Value.ConnectionString);

    public ValueTask DisposeAsync() => DataSource.DisposeAsync();
}
