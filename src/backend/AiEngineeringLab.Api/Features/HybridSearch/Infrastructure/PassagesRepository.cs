using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Pgvector;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;

/// <summary>One stored passage as the searches read it: its ID, its attribution and its text.</summary>
public sealed record StoredPassage(long Id, PassageSource Source, string Content);

/// <summary>
/// Reads and writes the <c>passages</c> table: the counts and checks of the stored passages, the loading of a batch,
/// the read of every passage for the lexical search and LAB-004's exact vector search.
/// </summary>
public sealed class PassagesRepository(
    HybridSearchDbContext context, HybridSearchDataSource database, IOptions<HybridSearchOptions> options)
{
    private const string Columns =
        "id, source_id, article_id, title, source_url, language, theme, paragraph_index, dataset_source, dataset_snapshot, dataset_revision, content";

    /// <summary>
    /// Every stored passage, for the lexical search. The embedding column is never read: BM25 needs only the text.
    /// Line endings are always "\n", so the text is the same whatever line endings the checkout uses.
    /// </summary>
    public static readonly string LexicalSql =
        $"SELECT {Columns} FROM {HybridSearchDbContext.Schema}.{HybridSearchDbContext.PassagesTable} ORDER BY source_id".ReplaceLineEndings("\n");

    /// <summary>
    /// LAB-004's exact search on this lab's table: no index and no WHERE clause; ties are ordered by source ID. The
    /// vector of the search text is a parameter.
    /// </summary>
    public static readonly string VectorSql = $"""
        SELECT {Columns}, embedding <=> @query AS distance
        FROM {HybridSearchDbContext.Schema}.{HybridSearchDbContext.PassagesTable}
        ORDER BY embedding <=> @query, source_id
        LIMIT @limit
        """.ReplaceLineEndings("\n");

    public Task<int> CountAsync(CancellationToken cancellationToken) => context.Passages.CountAsync(cancellationToken);

    /// <summary>True when a stored passage has another corpus SHA-256 or another model digest than these.</summary>
    public Task<bool> AnyNotFromAsync(string corpusSha256, string modelDigest, CancellationToken cancellationToken) =>
        context.Passages.AnyAsync(
            passage => passage.CorpusSha256 != corpusSha256 || passage.ModelDigest != modelDigest, cancellationToken);

    /// <summary>The SHA-256 of every corpus the stored passages were loaded from.</summary>
    public Task<List<string>> CorporaAsync(CancellationToken cancellationToken) =>
        context.Passages.Select(passage => passage.CorpusSha256).Distinct().ToListAsync(cancellationToken);

    /// <summary>The source IDs of every stored passage.</summary>
    public async Task<HashSet<string>> SourceIdsAsync(CancellationToken cancellationToken) =>
        (await context.Passages.Select(passage => passage.SourceId).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Stores one batch of passages and their embeddings in one transaction. Inserting the same passage twice is
    /// impossible (unique source ID, ON CONFLICT DO NOTHING).
    /// </summary>
    public async Task InsertBatchAsync(
        IReadOnlyList<CorpusRecord> batch, Corpus corpus, IReadOnlyList<float[]> embeddings, string digest, CancellationToken cancellationToken)
    {
        await using var connection = await database.DataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        for (var i = 0; i < batch.Count; i++)
        {
            await InsertAsync(connection, batch[i], corpus, embeddings[i], digest, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Every stored passage, in source ID order (<see cref="LexicalSql"/>).</summary>
    public async Task<List<StoredPassage>> ReadAllAsync(CancellationToken cancellationToken)
    {
        await using var command = database.DataSource.CreateCommand(LexicalSql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<StoredPassage>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(ReadRow(reader));
        return rows;
    }

    /// <summary>The <paramref name="limit"/> passages nearest to the query vector, with their cosine distance (<see cref="VectorSql"/>).</summary>
    public async Task<List<(StoredPassage Row, double Distance)>> NearestAsync(Vector query, int limit, CancellationToken cancellationToken)
    {
        await using var command = database.DataSource.CreateCommand(VectorSql);
        command.Parameters.AddWithValue("query", query);
        command.Parameters.AddWithValue("limit", limit);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<(StoredPassage, double)>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add((ReadRow(reader), reader.GetDouble(12)));
        return rows;
    }

    private static StoredPassage ReadRow(NpgsqlDataReader reader) => new(
        reader.GetInt64(0),
        new PassageSource(
            reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6),
            reader.GetInt32(7), reader.GetString(8), reader.GetString(9), reader.GetString(10)),
        reader.GetString(11));

    private async Task InsertAsync(
        NpgsqlConnection connection, CorpusRecord record, Corpus corpus, float[] embedding, string digest, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            $"""
            INSERT INTO {HybridSearchDbContext.Schema}.{HybridSearchDbContext.PassagesTable}
                (source_id, article_id, title, source_url, language, theme, paragraph_index, dataset_source, dataset_snapshot,
                 dataset_revision, corpus_sha256, content, embedding, model_tag, model_digest, embedding_profile)
            VALUES (@sourceId, @articleId, @title, @url, @language, @theme, @paragraphIndex, @dataset, @snapshot,
                    @revision, @corpusSha, @content, @embedding, @model, @digest, @profile)
            ON CONFLICT (source_id) DO NOTHING
            """, connection);
        command.Parameters.AddWithValue("sourceId", record.Id);
        command.Parameters.AddWithValue("articleId", record.ArticleId);
        command.Parameters.AddWithValue("title", record.Title);
        command.Parameters.AddWithValue("url", record.SourceUrl);
        command.Parameters.AddWithValue("language", record.Language);
        command.Parameters.AddWithValue("theme", record.Theme);
        command.Parameters.AddWithValue("paragraphIndex", record.ParagraphIndex);
        command.Parameters.AddWithValue("dataset", corpus.Source);
        command.Parameters.AddWithValue("snapshot", corpus.Snapshot);
        // The passage's own revision (decision of 2026-12-09); the manifest's "revision" identifies the whole selection.
        command.Parameters.AddWithValue("revision", record.RevisionId);
        command.Parameters.AddWithValue("corpusSha", corpus.Sha256);
        command.Parameters.AddWithValue("content", record.Text);
        command.Parameters.AddWithValue("embedding", new Vector(embedding));
        command.Parameters.AddWithValue("model", options.Value.Model);
        command.Parameters.AddWithValue("digest", digest);
        command.Parameters.AddWithValue("profile", HybridSearchOllamaClient.DocumentProfile);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
