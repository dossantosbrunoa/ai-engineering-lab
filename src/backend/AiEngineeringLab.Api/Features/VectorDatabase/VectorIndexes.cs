using System.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace AiEngineeringLab.Api.Features.VectorDatabase;

/// <summary>
/// Builds the HNSW and IVFFlat indexes with fixed SQL and settings and reports their state. The indexes are not
/// created by the migrations: they are built when the sample passages are completely loaded, because IVFFlat forms its
/// lists from the data that exists when it is built.
/// </summary>
public sealed class VectorIndexes(VectorDatabaseDbContext context, VectorDatabaseDataSource database)
{
    /// <summary>
    /// The SQL that builds one index. Identifiers and settings are fixed in code (CREATE INDEX cannot take
    /// parameters). Both use cosine distance (vector_cosine_ops).
    /// </summary>
    public static string CreateIndexSql(string method) => method switch
    {
        VectorDatabaseMethods.Hnsw =>
            $"CREATE INDEX {VectorDatabaseDbContext.HnswIndex} ON {VectorDatabaseDbContext.RecordsTable} " +
            $"USING hnsw ({VectorDatabaseDbContext.HnswColumn} vector_cosine_ops) " +
            $"WITH (m = {VectorDatabaseLimits.HnswM}, ef_construction = {VectorDatabaseLimits.HnswEfConstruction})",
        VectorDatabaseMethods.IvfFlat =>
            $"CREATE INDEX {VectorDatabaseDbContext.IvfflatIndex} ON {VectorDatabaseDbContext.RecordsTable} " +
            $"USING ivfflat ({VectorDatabaseDbContext.IvfflatColumn} vector_cosine_ops) " +
            $"WITH (lists = {VectorDatabaseLimits.IvfflatLists})",
        _ => throw new ArgumentOutOfRangeException(nameof(method)),
    };

    public static string IndexName(string method) => method == VectorDatabaseMethods.Hnsw
        ? VectorDatabaseDbContext.HnswIndex
        : VectorDatabaseDbContext.IvfflatIndex;

    /// <summary>
    /// Builds every index that is missing or was built with other settings (for example by an earlier version of the
    /// lab). Called when the collection is complete; an index that is already ready is kept, so this is idempotent.
    /// </summary>
    public async Task EnsureBuiltAsync(CancellationToken cancellationToken)
    {
        foreach (var index in await StatusAsync(cancellationToken))
        {
            if (!index.Ready) await BuildAsync(index.Method, cancellationToken);
        }
    }

    /// <summary>
    /// Drops and recreates the index in one transaction (a failed build keeps the previous index), measures only
    /// CREATE INDEX, then refreshes the table statistics with ANALYZE so the planner sees the current data.
    /// </summary>
    private async Task BuildAsync(string method, CancellationToken cancellationToken)
    {
        var records = await context.Records.CountAsync(cancellationToken);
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
                create.CommandText = CreateIndexSql(method);
                var stopwatch = Stopwatch.StartNew();
                await create.ExecuteNonQueryAsync(cancellationToken);
                milliseconds = stopwatch.Elapsed.TotalMilliseconds;
                await transaction.CommitAsync(cancellationToken);
            }

            await using var analyze = connection.CreateCommand();
            analyze.CommandText = $"ANALYZE {VectorDatabaseDbContext.RecordsTable}";
            await analyze.ExecuteNonQueryAsync(cancellationToken);
        }

        var build = await context.IndexBuilds.FindAsync([method], cancellationToken);
        if (build is null)
        {
            build = new VectorIndexBuild { Method = method };
            context.IndexBuilds.Add(build);
        }

        build.Lists = method == VectorDatabaseMethods.IvfFlat ? VectorDatabaseLimits.IvfflatLists : null;
        build.M = method == VectorDatabaseMethods.Hnsw ? VectorDatabaseLimits.HnswM : null;
        build.EfConstruction = method == VectorDatabaseMethods.Hnsw ? VectorDatabaseLimits.HnswEfConstruction : null;
        build.RecordCount = records;
        build.BuildMilliseconds = milliseconds;
        build.BuiltAt = DateTimeOffset.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// The state of both indexes, read from the database catalog (an index exists only if PostgreSQL has it), with
    /// the settings and build time recorded by the last successful build. An index is ready only when it was built
    /// with the lab's fixed settings, so an index left by an earlier version is rebuilt instead of being searched.
    /// </summary>
    public async Task<IReadOnlyList<IndexStatus>> StatusAsync(CancellationToken cancellationToken)
    {
        var sizes = new Dictionary<string, long>();
        await using (var command = database.DataSource.CreateCommand(
            "SELECT indexname, pg_relation_size(indexname::regclass) FROM pg_indexes WHERE tablename = @table AND indexname = ANY(@names)"))
        {
            command.Parameters.AddWithValue("table", VectorDatabaseDbContext.RecordsTable);
            command.Parameters.AddWithValue("names", new[] { VectorDatabaseDbContext.HnswIndex, VectorDatabaseDbContext.IvfflatIndex });
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) sizes[reader.GetString(0)] = reader.GetInt64(1);
        }

        var builds = await context.IndexBuilds.AsNoTracking().ToDictionaryAsync(build => build.Method, cancellationToken);
        return [.. VectorDatabaseMethods.Indexed.Select(method =>
        {
            var exists = sizes.TryGetValue(IndexName(method), out var size);
            builds.TryGetValue(method, out var build);
            return exists && build is not null && HasFixedSettings(build)
                ? new IndexStatus(method, true, build.Lists, build.M, build.EfConstruction, size, build.BuildMilliseconds, build.RecordCount)
                : new IndexStatus(method, false, null, null, null, null, null, null);
        })];
    }

    private static bool HasFixedSettings(VectorIndexBuild build) => build.Method == VectorDatabaseMethods.IvfFlat
        ? build.Lists == VectorDatabaseLimits.IvfflatLists
        : build.M == VectorDatabaseLimits.HnswM && build.EfConstruction == VectorDatabaseLimits.HnswEfConstruction;
}
