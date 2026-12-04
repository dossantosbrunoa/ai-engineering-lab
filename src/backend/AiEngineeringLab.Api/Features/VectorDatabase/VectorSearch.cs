using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pgvector;

namespace AiEngineeringLab.Api.Features.VectorDatabase;

/// <summary>
/// Finds the K stored passages closest to the learner's text with exact search, HNSW or IVFFlat, checks the executed
/// plan, times the query and compares each approximate result with the exact one (recall).
/// </summary>
public sealed class VectorSearch(
    VectorDatabaseDbContext context, VectorDatabaseDataSource database, VectorIndexes indexes, VectorCollection collection)
{
    private sealed record Row(long Id, string Kind, string Content, RecordSource? Source, double Distance);

    /// <summary>
    /// The search query. The vector of the search text is a parameter and the ORDER BY is the bare distance operator,
    /// so PostgreSQL can use a vector index. Exact search orders ties by ID too; the indexed searches cannot, because
    /// a second sort key would stop the index from being used. There is no WHERE clause: the search text is not stored.
    /// Line endings are always "\n", so the text is the same whatever line endings the checkout uses.
    /// </summary>
    public static string SearchSql(string method)
    {
        var column = method == VectorDatabaseMethods.IvfFlat ? VectorDatabaseDbContext.IvfflatColumn : VectorDatabaseDbContext.HnswColumn;
        var orderBy = method == VectorDatabaseMethods.Exact ? $"{column} <=> @query, id" : $"{column} <=> @query";
        return $"""
            SELECT id, kind, content, source_id, article_id, title, source_url, language, dataset_source, dataset_snapshot,
                   dataset_revision, {column} <=> @query AS distance
            FROM {VectorDatabaseDbContext.RecordsTable}
            ORDER BY {orderBy}
            LIMIT @limit
            """.ReplaceLineEndings("\n");
    }

    /// <summary>
    /// The planner settings for one method, applied with set_config(..., true), which is SET LOCAL: they end with the
    /// transaction. Turning a scan type off only discourages it; the plan is checked afterwards.
    /// </summary>
    public static IReadOnlyList<(string Name, string Value)> PlannerSettings(string method, int efSearch, int probes) => method switch
    {
        VectorDatabaseMethods.Exact => [("enable_indexscan", "off")],
        VectorDatabaseMethods.Hnsw => [("enable_seqscan", "off"), ("hnsw.ef_search", efSearch.ToString(System.Globalization.CultureInfo.InvariantCulture))],
        VectorDatabaseMethods.IvfFlat => [("enable_seqscan", "off"), ("ivfflat.probes", probes.ToString(System.Globalization.CultureInfo.InvariantCulture))],
        _ => throw new ArgumentOutOfRangeException(nameof(method)),
    };

    public async Task<Outcome<SearchResponse>> SearchAsync(SearchRequest request, CancellationToken cancellationToken)
    {
        var k = request.K!.Value;
        var methods = request.Methods!;
        var efSearch = VectorDatabaseValidator.EffectiveEfSearch(request);
        var probes = request.Probes ?? VectorDatabaseLimits.DefaultProbes;

        var records = await context.Records.CountAsync(cancellationToken);
        if (records < k)
        {
            return Outcome<SearchResponse>.Failure(VectorDatabaseErrorCodes.NotEnoughRecords, "k", new() { ["required"] = k, ["available"] = records });
        }

        var indexStatus = await indexes.StatusAsync(cancellationToken);
        foreach (var method in methods.Where(VectorDatabaseMethods.Indexed.Contains))
        {
            if (!indexStatus.Single(index => index.Method == method).Ready)
            {
                return Outcome<SearchResponse>.Failure(VectorDatabaseErrorCodes.IndexNotReady, "methods", new() { ["method"] = method });
            }
        }

        var lists = indexStatus.Single(index => index.Method == VectorDatabaseMethods.IvfFlat).Lists ?? VectorDatabaseLimits.MaxIvfflatLists;
        if (methods.Contains(VectorDatabaseMethods.IvfFlat) && probes > lists)
        {
            return Outcome<SearchResponse>.Failure(VectorDatabaseErrorCodes.ProbesOutOfRange, "probes", new() { ["min"] = 1, ["max"] = lists });
        }

        // Embedding happens after the checks above, so a request that cannot run never waits for Ollama, and before
        // the searches, so its time is never part of a measured search time.
        var (embedding, embedError) = await collection.EmbedQueryAsync(request.Text!, cancellationToken);
        if (embedError is not null) return new(null, embedError);
        var query = new Vector(embedding!);

        await using var connection = await database.DataSource.OpenConnectionAsync(cancellationToken);

        // The baseline for recall: exact search, K + 1 rows so a tie at the boundary can be detected.
        var (baseline, _) = await RunAsync(connection, VectorDatabaseMethods.Exact, query, k + 1, efSearch, probes, timedRuns: 0, cancellationToken);
        var exactIds = baseline.Take(k).Select(row => row.Id).ToList();
        var boundaryTie = SearchMetrics.HasBoundaryTie([.. baseline.Select(row => row.Distance)], k);

        var results = new List<MethodResult>();
        foreach (var method in methods)
        {
            var (rows, timing) = await RunAsync(connection, method, query, k, efSearch, probes, VectorDatabaseLimits.TimedRuns, cancellationToken);
            var planMatches = timing.MethodUsed == SearchPlanReader.Expected(method);
            var ids = rows.Select(row => row.Id).ToList();
            var isApproximate = method != VectorDatabaseMethods.Exact;
            results.Add(new MethodResult(
                method,
                timing.MethodUsed,
                planMatches,
                [.. rows.Select((row, index) => new SearchResultItem(index + 1, row.Id, row.Kind, VectorCollection.TextStart(row.Content), row.Source, row.Distance))],
                SearchMetrics.Median(timing.Runs),
                timing.Runs,
                isApproximate && planMatches ? SearchMetrics.Recall(exactIds, ids, k, records) : null,
                isApproximate ? SearchMetrics.Missed(exactIds, ids) : [],
                isApproximate && boundaryTie,
                Settings(method, efSearch, probes, lists)));
        }

        var exactNeighbors = baseline.Take(k)
            .Select((row, index) => new SearchResultItem(index + 1, row.Id, row.Kind, VectorCollection.TextStart(row.Content), row.Source, row.Distance))
            .ToList();
        return Outcome<SearchResponse>.Success(new SearchResponse(k, records, VectorDatabaseOllamaClient.QueryProfile, exactNeighbors, results));
    }

    private static IReadOnlyDictionary<string, int> Settings(string method, int efSearch, int probes, int lists) => method switch
    {
        VectorDatabaseMethods.Hnsw => new Dictionary<string, int>
        {
            ["efSearch"] = efSearch,
            ["m"] = VectorDatabaseLimits.HnswM,
            ["efConstruction"] = VectorDatabaseLimits.HnswEfConstruction,
        },
        VectorDatabaseMethods.IvfFlat => new Dictionary<string, int> { ["probes"] = probes, ["lists"] = lists },
        _ => new Dictionary<string, int>(),
    };

    private sealed record Timing(string MethodUsed, IReadOnlyList<double> Runs);

    /// <summary>
    /// In one transaction: applies the method's settings, reads the plan with EXPLAIN (not timed), runs the query
    /// once untimed (warm-up) and then <paramref name="timedRuns"/> timed times. The timed boundary is executing the
    /// query and reading all rows; it never includes embedding, EXPLAIN or index builds.
    /// </summary>
    private static async Task<(IReadOnlyList<Row> Rows, Timing Timing)> RunAsync(
        NpgsqlConnection connection, string method, Vector query, int limit, int efSearch, int probes,
        int timedRuns, CancellationToken cancellationToken)
    {
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        foreach (var (name, value) in PlannerSettings(method, efSearch, probes))
        {
            await using var set = new NpgsqlCommand("SELECT set_config(@name, @value, true)", connection, transaction);
            set.Parameters.AddWithValue("name", name);
            set.Parameters.AddWithValue("value", value);
            await set.ExecuteScalarAsync(cancellationToken);
        }

        var sql = SearchSql(method);
        string methodUsed;
        await using (var explain = Command($"EXPLAIN (FORMAT JSON) {sql}"))
        {
            methodUsed = SearchPlanReader.MethodUsed((string)(await explain.ExecuteScalarAsync(cancellationToken))!);
        }

        var rows = await ReadAsync(cancellationToken);
        var runs = new List<double>();
        for (var i = 0; i < timedRuns; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            rows = await ReadAsync(cancellationToken);
            runs.Add(stopwatch.Elapsed.TotalMilliseconds);
        }

        await transaction.CommitAsync(cancellationToken);
        return (rows, new Timing(methodUsed, runs));

        NpgsqlCommand Command(string text)
        {
            var command = new NpgsqlCommand(text, connection, transaction);
            command.Parameters.AddWithValue("query", query);
            command.Parameters.AddWithValue("limit", limit);
            return command;
        }

        async Task<IReadOnlyList<Row>> ReadAsync(CancellationToken token)
        {
            await using var command = Command(sql);
            await using var reader = await command.ExecuteReaderAsync(token);
            var result = new List<Row>();
            while (await reader.ReadAsync(token))
            {
                string? Text(int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
                result.Add(new Row(
                    reader.GetInt64(0), reader.GetString(1), reader.GetString(2),
                    VectorCollection.Source(Text(3), Text(4), Text(5), Text(6), Text(7), Text(8), Text(9), Text(10)),
                    reader.GetDouble(11)));
            }

            return result;
        }
    }
}
