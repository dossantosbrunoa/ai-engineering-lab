using System.Diagnostics;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Repositories;

/// <summary>
/// The HNSW and IVFFlat indexes and the <c>vector_index_builds</c> table that records each build: the fixed SQL that
/// builds and drops the indexes, the indexes PostgreSQL has, and the settings and time recorded by each build. The
/// indexes are not created by the migrations; <c>IndexRunner</c> decides when to build them.
/// </summary>
public sealed class VectorIndexBuildsRepository(VectorSearchDbContext context, VectorSearchDataSource database)
    : IVectorIndexBuildsRepository
{
    /// <summary>
    /// The SQL that builds one index for a collection of <paramref name="records"/> records. Identifiers and settings
    /// come from code, never from a request (CREATE INDEX cannot take parameters). Both use cosine distance
    /// (vector_cosine_ops).
    /// </summary>
    public static string CreateIndexSql(string method, int records) => VectorIndex.For(method, records) switch
    {
        { Method: VectorSearchMethods.Hnsw } index =>
            $"CREATE INDEX {VectorSearchDbContext.HnswIndex} ON {VectorSearchDbContext.RecordsTable} " +
            $"USING hnsw ({VectorSearchDbContext.HnswColumn} vector_cosine_ops) " +
            $"WITH (m = {index.M}, ef_construction = {index.EfConstruction})",
        { Method: VectorSearchMethods.IvfFlat } index =>
            $"CREATE INDEX {VectorSearchDbContext.IvfflatIndex} ON {VectorSearchDbContext.RecordsTable} " +
            $"USING ivfflat ({VectorSearchDbContext.IvfflatColumn} vector_cosine_ops) " +
            $"WITH (lists = {index.Lists})",
        _ => throw new ArgumentOutOfRangeException(nameof(method)),
    };

    private static string IndexName(string method) => method == VectorSearchMethods.Hnsw
        ? VectorSearchDbContext.HnswIndex
        : VectorSearchDbContext.IvfflatIndex;

    /// <summary>
    /// Drops both vector indexes in the caller's transaction. The loading calls it in the transaction that stores the
    /// first new passages (<see cref="VectorRecordsRepository.InsertBatchAsync"/>), so the indexes are dropped only if
    /// those passages are stored too.
    /// </summary>
    public static async Task DropAllAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        foreach (var method in VectorSearchMethods.Indexed)
        {
            await using var drop = new NpgsqlCommand { Connection = connection, Transaction = transaction };
            drop.CommandText = $"DROP INDEX IF EXISTS {IndexName(method)}";
            await drop.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Drops and recreates one index for <paramref name="records"/> records in one transaction (a failed build keeps
    /// the previous index), measures only CREATE INDEX, refreshes the table statistics with ANALYZE so the planner sees
    /// the current data, and records the build's settings and time.
    /// </summary>
    public async Task BuildAsync(string method, int records, TimeSpan commandTimeout, CancellationToken cancellationToken)
    {
        double milliseconds;
        await using (var connection = await database.DataSource.OpenConnectionAsync(cancellationToken))
        {
            await using (var transaction = await connection.BeginTransactionAsync(cancellationToken))
            {
                await using (var drop = connection.CreateCommand())
                {
                    drop.CommandText = $"DROP INDEX IF EXISTS {IndexName(method)}";
                    await drop.ExecuteNonQueryAsync(cancellationToken);
                }

                await using var create = connection.CreateCommand();
                create.CommandText = CreateIndexSql(method, records);
                create.CommandTimeout = (int)Math.Ceiling(commandTimeout.TotalSeconds);
                var stopwatch = Stopwatch.StartNew();
                await create.ExecuteNonQueryAsync(cancellationToken);
                milliseconds = stopwatch.Elapsed.TotalMilliseconds;
                await transaction.CommitAsync(cancellationToken);
            }

            await using var analyze = connection.CreateCommand();
            analyze.CommandText = $"ANALYZE {VectorSearchDbContext.RecordsTable}";
            analyze.CommandTimeout = (int)Math.Ceiling(commandTimeout.TotalSeconds);
            await analyze.ExecuteNonQueryAsync(cancellationToken);
        }

        var build = await context.IndexBuilds.FindAsync([method], cancellationToken);
        if (build is null)
        {
            build = new VectorIndexBuild { Method = method };
            context.IndexBuilds.Add(build);
        }

        var index = VectorIndex.For(method, records);
        build.Lists = index.Lists;
        build.M = index.M;
        build.EfConstruction = index.EfConstruction;
        build.RecordCount = index.RecordCount;
        build.BuildMilliseconds = milliseconds;
        build.BuiltAt = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>The size in bytes of each vector index PostgreSQL has, read from its catalog, by method.</summary>
    public async Task<IReadOnlyDictionary<string, long>> ExistingIndexSizesAsync(CancellationToken cancellationToken)
    {
        var methods = VectorSearchMethods.Indexed.ToDictionary(IndexName);
        var sizes = new Dictionary<string, long>();
        await using var command = database.DataSource.CreateCommand(
            "SELECT indexname, pg_relation_size(indexname::regclass) FROM pg_indexes WHERE tablename = @table AND indexname = ANY(@names)");
        command.Parameters.AddWithValue("table", VectorSearchDbContext.RecordsTable);
        command.Parameters.AddWithValue("names", methods.Keys.ToArray());
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) sizes[methods[reader.GetString(0)]] = reader.GetInt64(1);
        return sizes;
    }

    /// <summary>The last successful build of each method, by method.</summary>
    public async Task<IReadOnlyDictionary<string, IndexBuildResult>> BuildsAsync(CancellationToken cancellationToken) =>
        await context.IndexBuilds.AsNoTracking().ToDictionaryAsync(
            build => build.Method,
            build => new IndexBuildResult(
                new VectorIndex(build.Method, build.RecordCount, build.Lists, build.M, build.EfConstruction), build.BuildMilliseconds),
            cancellationToken);
}
