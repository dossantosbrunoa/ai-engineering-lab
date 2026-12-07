using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AiEngineeringLab.Api.Features.VectorDatabase;

/// <summary>
/// Builds the HNSW and IVFFlat indexes with fixed SQL and settings and reports their state. The indexes are not
/// created by the migrations: the background loading builds them when the sample passages of the chosen size are
/// completely loaded, because IVFFlat forms its lists from the data that exists when it is built, and its number of
/// lists depends on the size of the collection (<see cref="VectorDatabaseLimits.IvfflatListsFor"/>).
/// </summary>
public sealed class VectorIndexes(VectorDatabaseDbContext context, VectorDatabaseDataSource database)
{
    /// <summary>
    /// The SQL that builds one index for a collection of <paramref name="records"/> records. Identifiers and settings
    /// come from code, never from a request (CREATE INDEX cannot take parameters). Both use cosine distance
    /// (vector_cosine_ops).
    /// </summary>
    public static string CreateIndexSql(string method, int records) => method switch
    {
        VectorDatabaseMethods.Hnsw =>
            $"CREATE INDEX {VectorDatabaseDbContext.HnswIndex} ON {VectorDatabaseDbContext.RecordsTable} " +
            $"USING hnsw ({VectorDatabaseDbContext.HnswColumn} vector_cosine_ops) " +
            $"WITH (m = {VectorDatabaseLimits.HnswM}, ef_construction = {VectorDatabaseLimits.HnswEfConstruction})",
        VectorDatabaseMethods.IvfFlat =>
            $"CREATE INDEX {VectorDatabaseDbContext.IvfflatIndex} ON {VectorDatabaseDbContext.RecordsTable} " +
            $"USING ivfflat ({VectorDatabaseDbContext.IvfflatColumn} vector_cosine_ops) " +
            $"WITH (lists = {VectorDatabaseLimits.IvfflatListsFor(records)})",
        _ => throw new ArgumentOutOfRangeException(nameof(method)),
    };

    public static string IndexName(string method) => method == VectorDatabaseMethods.Hnsw
        ? VectorDatabaseDbContext.HnswIndex
        : VectorDatabaseDbContext.IvfflatIndex;

    /// <summary>
    /// Builds, one after the other, every index that is not ready (missing, built with other settings, or built for a
    /// collection of another size), telling <paramref name="onBuilding"/> which one starts. Called by the background
    /// loading when the collection is complete, with its own time limit for CREATE INDEX. An index that is ready is
    /// kept, so this is idempotent. Returns the methods built.
    /// </summary>
    public async Task<IReadOnlyList<string>> BuildPendingAsync(Action<string> onBuilding, TimeSpan commandTimeout, CancellationToken cancellationToken)
    {
        var notReady = (await StatusAsync(cancellationToken)).Where(index => !index.Ready).Select(index => index.Method).ToList();
        foreach (var method in notReady)
        {
            onBuilding(method);
            await BuildAsync(method, commandTimeout, cancellationToken);
        }

        return notReady;
    }

    /// <summary>
    /// Drops both vector indexes. The background loading calls it before it stores more passages: an index built for
    /// fewer records is no longer ready (<see cref="IsCurrent"/>) and is rebuilt at the end anyway, and without it
    /// each new row does not also have to be added to the index. It runs in the caller's transaction, the one that
    /// stores the first new passages, so the indexes are dropped only if those passages are stored too.
    /// </summary>
    public static async Task DropAllAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        foreach (var method in VectorDatabaseMethods.Indexed)
        {
            await using var drop = new NpgsqlCommand { Connection = connection, Transaction = transaction };
            drop.CommandText = $"DROP INDEX IF EXISTS {IndexName(method)}";
            await drop.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Drops and recreates the index in one transaction (a failed build keeps the previous index), measures only
    /// CREATE INDEX, then refreshes the table statistics with ANALYZE so the planner sees the current data.
    /// </summary>
    private async Task BuildAsync(string method, TimeSpan commandTimeout, CancellationToken cancellationToken)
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
                create.CommandText = CreateIndexSql(method, records);
                create.CommandTimeout = (int)Math.Ceiling(commandTimeout.TotalSeconds);
                var stopwatch = Stopwatch.StartNew();
                await create.ExecuteNonQueryAsync(cancellationToken);
                milliseconds = stopwatch.Elapsed.TotalMilliseconds;
                await transaction.CommitAsync(cancellationToken);
            }

            await using var analyze = connection.CreateCommand();
            analyze.CommandText = $"ANALYZE {VectorDatabaseDbContext.RecordsTable}";
            analyze.CommandTimeout = (int)Math.Ceiling(commandTimeout.TotalSeconds);
            await analyze.ExecuteNonQueryAsync(cancellationToken);
        }

        var build = await context.IndexBuilds.FindAsync([method], cancellationToken);
        if (build is null)
        {
            build = new VectorIndexBuild { Method = method };
            context.IndexBuilds.Add(build);
        }

        build.Lists = method == VectorDatabaseMethods.IvfFlat ? VectorDatabaseLimits.IvfflatListsFor(records) : null;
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
    /// with the lab's settings for the records stored now, so an index left by an earlier version, or built before the
    /// collection grew, is rebuilt instead of being searched.
    /// </summary>
    public async Task<IReadOnlyList<IndexStatus>> StatusAsync(CancellationToken cancellationToken)
    {
        var records = await context.Records.CountAsync(cancellationToken);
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
            return exists && build is not null && IsCurrent(build, records)
                ? new IndexStatus(method, true, build.Lists, build.M, build.EfConstruction, size, build.BuildMilliseconds, build.RecordCount)
                : new IndexStatus(method, false, null, null, null, null, null, null);
        })];
    }

    /// <summary>Built from the records stored now, with the settings the lab uses for that many records.</summary>
    public static bool IsCurrent(VectorIndexBuild build, int records) =>
        build.RecordCount == records &&
        (build.Method == VectorDatabaseMethods.IvfFlat
            ? build.Lists == VectorDatabaseLimits.IvfflatListsFor(records)
            : build.M == VectorDatabaseLimits.HnswM && build.EfConstruction == VectorDatabaseLimits.HnswEfConstruction);
}
