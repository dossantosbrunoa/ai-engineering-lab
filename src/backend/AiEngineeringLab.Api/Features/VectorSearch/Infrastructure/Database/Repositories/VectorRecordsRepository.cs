using System.Diagnostics;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Entities;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Pgvector;

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Repositories;

/// <summary>
/// Reads and writes the <c>vector_records</c> table: the counts and checks of the stored passages, the loading of a
/// batch and the nearest-neighbor search query with its planner settings, plan and timing.
/// </summary>
public sealed class VectorRecordsRepository(
    VectorSearchDbContext context, VectorSearchDataSource database, IOptions<VectorSearchOptions> options)
{
    /// <summary>
    /// The search query. The vector of the search text is a parameter and the ORDER BY is the bare distance operator,
    /// so PostgreSQL can use a vector index. Exact search orders ties by ID too; the indexed searches cannot, because
    /// a second sort key would stop the index from being used. There is no WHERE clause: the search text is not stored.
    /// Line endings are always "\n", so the text is the same whatever line endings the checkout uses.
    /// </summary>
    public static string SearchSql(string method)
    {
        var column = method == VectorSearchMethods.IvfFlat ? VectorSearchDbContext.IvfflatColumn : VectorSearchDbContext.HnswColumn;
        var orderBy = method == VectorSearchMethods.Exact ? $"{column} <=> @query, id" : $"{column} <=> @query";
        return $"""
            SELECT id, kind, content, source_id, article_id, title, source_url, language, dataset_source, dataset_snapshot,
                   dataset_revision, {column} <=> @query AS distance
            FROM {VectorSearchDbContext.RecordsTable}
            ORDER BY {orderBy}
            LIMIT @limit
            """.ReplaceLineEndings("\n");
    }

    /// <summary>
    /// The planner settings for one method, applied with set_config(..., true), which is SET LOCAL: they end with the
    /// transaction. Turning a scan type off only discourages it; the caller checks the plan afterwards.
    /// </summary>
    public static IReadOnlyList<(string Name, string Value)> PlannerSettings(string method, int efSearch, int probes) => method switch
    {
        VectorSearchMethods.Exact => [("enable_indexscan", "off")],
        VectorSearchMethods.Hnsw => [("enable_seqscan", "off"), ("hnsw.ef_search", efSearch.ToString(System.Globalization.CultureInfo.InvariantCulture))],
        VectorSearchMethods.IvfFlat => [("enable_seqscan", "off"), ("ivfflat.probes", probes.ToString(System.Globalization.CultureInfo.InvariantCulture))],
        _ => throw new ArgumentOutOfRangeException(nameof(method)),
    };

    public Task<int> CountAsync(CancellationToken cancellationToken) => context.Records.CountAsync(cancellationToken);

    public Task<int> CountSeedAsync(CancellationToken cancellationToken) =>
        context.Records.CountAsync(record => record.Kind == VectorRecord.SeedKind, cancellationToken);

    /// <summary>How many stored passages have one of these IDs and were loaded from this corpus.</summary>
    public Task<int> CountFromCorpusAsync(string[] ids, string corpusSha256, CancellationToken cancellationToken) =>
        context.Records.CountAsync(
            record => record.SourceId != null && ids.Contains(record.SourceId) && record.CorpusSha256 == corpusSha256,
            cancellationToken);

    /// <summary>True when a stored sample passage was loaded from another corpus.</summary>
    public Task<bool> HasSeedFromAnotherCorpusAsync(string corpusSha256, CancellationToken cancellationToken) =>
        context.Records.AnyAsync(
            record => record.Kind == VectorRecord.SeedKind && record.CorpusSha256 != null && record.CorpusSha256 != corpusSha256,
            cancellationToken);

    /// <summary>The SHA-256 of every corpus the stored sample passages were loaded from.</summary>
    public Task<List<string>> SeedCorporaAsync(CancellationToken cancellationToken) =>
        context.Records
            .Where(record => record.Kind == VectorRecord.SeedKind && record.CorpusSha256 != null)
            .Select(record => record.CorpusSha256!).Distinct().ToListAsync(cancellationToken);

    /// <summary>The digest of the model that produced the stored vectors, or null when nothing is stored.</summary>
    public async Task<string?> StoredDigestAsync(CancellationToken cancellationToken) =>
        await context.Records.Select(record => record.ModelDigest).FirstOrDefaultAsync(cancellationToken);

    /// <summary>Which of these source IDs are stored.</summary>
    public async Task<HashSet<string>> StoredSourceIdsAsync(string[] ids, CancellationToken cancellationToken) =>
        (await context.Records.Where(record => record.SourceId != null && ids.Contains(record.SourceId))
            .Select(record => record.SourceId!).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Stores one batch of passages and their embeddings in one transaction. Inserting the same passage twice is
    /// impossible (unique source ID, ON CONFLICT DO NOTHING). With <paramref name="dropIndexesFirst"/>, the same
    /// transaction first drops both vector indexes (<see cref="VectorIndexBuildsRepository.DropAllAsync"/>): DDL is
    /// transactional in PostgreSQL, so the indexes are dropped only if the batch is stored.
    /// </summary>
    public async Task InsertBatchAsync(
        IReadOnlyList<CorpusRecord> batch, Corpus corpus, IReadOnlyList<float[]> embeddings, string digest, bool dropIndexesFirst,
        CancellationToken cancellationToken)
    {
        await using var connection = await database.DataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        if (dropIndexesFirst) await VectorIndexBuildsRepository.DropAllAsync(connection, transaction, cancellationToken);

        for (var i = 0; i < batch.Count; i++)
        {
            await InsertAsync(connection, batch[i], corpus, embeddings[i], digest, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Runs one search in its own transaction: applies the method's settings, reads the plan with EXPLAIN (not timed),
    /// runs the query once untimed (warm-up) and then <paramref name="timedRuns"/> timed times. The timed boundary is
    /// executing the query and reading all rows; it never includes opening the connection, embedding, EXPLAIN or index
    /// builds. <paramref name="efSearch"/> applies only to HNSW and <paramref name="probes"/> only to IVFFlat.
    /// </summary>
    public async Task<SearchRunReadModel> SearchAsync(
        string method, float[] query, int limit, int timedRuns, int efSearch, int probes, CancellationToken cancellationToken)
    {
        var vector = new Vector(query);
        await using var connection = await database.DataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        foreach (var (name, value) in PlannerSettings(method, efSearch, probes))
        {
            await using var set = new NpgsqlCommand("SELECT set_config(@name, @value, true)", connection, transaction);
            set.Parameters.AddWithValue("name", name);
            set.Parameters.AddWithValue("value", value);
            await set.ExecuteScalarAsync(cancellationToken);
        }

        var sql = SearchSql(method);
        string plan;
        await using (var explain = Command($"EXPLAIN (FORMAT JSON) {sql}"))
        {
            plan = (string)(await explain.ExecuteScalarAsync(cancellationToken))!;
        }

        var rows = await ReadAsync(cancellationToken);
        var timings = new List<double>();
        for (var i = 0; i < timedRuns; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            rows = await ReadAsync(cancellationToken);
            timings.Add(stopwatch.Elapsed.TotalMilliseconds);
        }

        await transaction.CommitAsync(cancellationToken);
        return new SearchRunReadModel(rows, plan, timings);

        NpgsqlCommand Command(string text)
        {
            var command = new NpgsqlCommand(text, connection, transaction);
            command.Parameters.AddWithValue("query", vector);
            command.Parameters.AddWithValue("limit", limit);
            return command;
        }

        async Task<IReadOnlyList<NearestRecordReadModel>> ReadAsync(CancellationToken token)
        {
            await using var command = Command(sql);
            await using var reader = await command.ExecuteReaderAsync(token);
            var result = new List<NearestRecordReadModel>();
            while (await reader.ReadAsync(token))
            {
                string? Text(int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
                result.Add(new NearestRecordReadModel(
                    reader.GetInt64(0), reader.GetString(1), reader.GetString(2),
                    Source(Text(3), Text(4), Text(5), Text(6), Text(7), Text(8), Text(9), Text(10)),
                    reader.GetDouble(11)));
            }

            return result;
        }
    }

    /// <summary>The attribution of a stored passage, or null when its metadata is incomplete.</summary>
    private static RecordSource? Source(
        string? sourceId, string? articleId, string? title, string? url, string? language, string? dataset, string? snapshot, string? revision) =>
        sourceId is null || articleId is null || title is null || url is null || language is null || dataset is null || snapshot is null || revision is null
            ? null
            : new RecordSource(sourceId, articleId, title, url, language, dataset, snapshot, revision);

    private async Task InsertAsync(
        NpgsqlConnection connection, CorpusRecord record, Corpus corpus, float[] embedding, string digest, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            $"""
            INSERT INTO {VectorSearchDbContext.RecordsTable}
                (kind, source_id, article_id, title, source_url, language, dataset_source, dataset_snapshot, dataset_revision, corpus_sha256,
                 content, {VectorSearchDbContext.HnswColumn}, {VectorSearchDbContext.IvfflatColumn}, model_tag, model_digest, embedding_profile)
            VALUES ('seed', @sourceId, @articleId, @title, @url, @language, @dataset, @snapshot, @revision, @corpusSha,
                    @content, @embedding, @embedding, @model, @digest, @profile)
            ON CONFLICT (source_id) DO NOTHING
            """, connection);
        command.Parameters.AddWithValue("sourceId", record.Id);
        command.Parameters.AddWithValue("articleId", record.ArticleId);
        command.Parameters.AddWithValue("title", record.Title);
        command.Parameters.AddWithValue("url", record.SourceUrl);
        command.Parameters.AddWithValue("language", record.Language);
        command.Parameters.AddWithValue("dataset", corpus.Source);
        command.Parameters.AddWithValue("snapshot", corpus.Snapshot);
        command.Parameters.AddWithValue("revision", corpus.Revision);
        command.Parameters.AddWithValue("corpusSha", corpus.Sha256);
        command.Parameters.AddWithValue("content", record.Text);
        command.Parameters.AddWithValue("embedding", new Vector(embedding));
        command.Parameters.AddWithValue("model", options.Value.Model);
        command.Parameters.AddWithValue("digest", digest);
        command.Parameters.AddWithValue("profile", EmbeddingFormats.DocumentProfile);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
