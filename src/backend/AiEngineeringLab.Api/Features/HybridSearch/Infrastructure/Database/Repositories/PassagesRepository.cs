using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Pgvector;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Repositories;

/// <summary>
/// Reads and writes the <c>passages</c> table: the counts and checks of the stored passages, the loading of a batch,
/// the read of every passage for the lexical search and LAB-004's exact vector search.
/// </summary>
public sealed class PassagesRepository(
    HybridSearchDbContext context, HybridSearchDataSource database, IOptions<HybridSearchOptions> options)
    : IPassagesRepository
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

    /// <summary>Every pair of corpus SHA-256 and model digest the stored passages came from: only one when they are consistent.</summary>
    public async Task<IReadOnlyCollection<(string CorpusSha256, string ModelDigest)>> OriginsAsync(CancellationToken cancellationToken)
    {
        var origins = await context.Passages
            .Select(passage => new { passage.CorpusSha256, passage.ModelDigest }).Distinct().ToListAsync(cancellationToken);
        return [.. origins.Select(origin => (origin.CorpusSha256, origin.ModelDigest))];
    }

    /// <summary>The source IDs of every stored passage.</summary>
    public async Task<HashSet<string>> SourceIdsAsync(CancellationToken cancellationToken) =>
        (await context.Passages.Select(passage => passage.SourceId).ToListAsync(cancellationToken)).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Stores one batch of passages and their embeddings in one transaction. Inserting the same passage twice is
    /// impossible (unique source ID, ON CONFLICT DO NOTHING).
    /// </summary>
    public async Task InsertBatchAsync(
        IReadOnlyList<CorpusPassage> batch, string corpusSha256, IReadOnlyList<float[]> embeddings, string digest, CancellationToken cancellationToken)
    {
        await using var connection = await database.DataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        for (var i = 0; i < batch.Count; i++)
        {
            await InsertAsync(connection, batch[i], corpusSha256, embeddings[i], digest, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Every stored passage, in source ID order (<see cref="LexicalSql"/>).</summary>
    public async Task<List<CorpusPassage>> ReadAllAsync(CancellationToken cancellationToken)
    {
        await using var command = database.DataSource.CreateCommand(LexicalSql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<CorpusPassage>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(ReadPassage(reader));
        return rows;
    }

    /// <summary>The <paramref name="limit"/> passages nearest to the query vector, with their cosine distance (<see cref="VectorSql"/>).</summary>
    public async Task<List<NearestPassageResult>> NearestAsync(float[] query, int limit, CancellationToken cancellationToken)
    {
        await using var command = database.DataSource.CreateCommand(VectorSql);
        command.Parameters.AddWithValue("query", new Vector(query));
        command.Parameters.AddWithValue("limit", limit);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<NearestPassageResult>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(new(ReadPassage(reader), reader.GetDouble(12)));
        return rows;
    }

    /// <summary>The passage of a row that starts with <see cref="Columns"/>.</summary>
    private static CorpusPassage ReadPassage(NpgsqlDataReader reader) => new(
        new PassageSource(
            reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6),
            reader.GetInt32(7), reader.GetString(8), reader.GetString(9), reader.GetString(10)),
        reader.GetString(11),
        reader.GetInt64(0));

    private async Task InsertAsync(
        NpgsqlConnection connection, CorpusPassage passage, string corpusSha256, float[] embedding, string digest, CancellationToken cancellationToken)
    {
        var source = passage.Source;
        await using var command = new NpgsqlCommand(
            $"""
            INSERT INTO {HybridSearchDbContext.Schema}.{HybridSearchDbContext.PassagesTable}
                (source_id, article_id, title, source_url, language, theme, paragraph_index, dataset_source, dataset_snapshot,
                 dataset_revision, corpus_sha256, content, embedding, model_tag, model_digest, embedding_profile)
            VALUES (@sourceId, @articleId, @title, @url, @language, @theme, @paragraphIndex, @dataset, @snapshot,
                    @revision, @corpusSha, @content, @embedding, @model, @digest, @profile)
            ON CONFLICT (source_id) DO NOTHING
            """, connection);
        command.Parameters.AddWithValue("sourceId", source.SourceId);
        command.Parameters.AddWithValue("articleId", source.ArticleId);
        command.Parameters.AddWithValue("title", source.Title);
        command.Parameters.AddWithValue("url", source.SourceUrl);
        command.Parameters.AddWithValue("language", source.Language);
        command.Parameters.AddWithValue("theme", source.Theme);
        command.Parameters.AddWithValue("paragraphIndex", source.ParagraphIndex);
        command.Parameters.AddWithValue("dataset", source.DatasetSource);
        command.Parameters.AddWithValue("snapshot", source.DatasetSnapshot);
        // The passage's own revision (decision of 2026-12-09); the manifest's "revision" identifies the whole selection.
        command.Parameters.AddWithValue("revision", source.DatasetRevision);
        command.Parameters.AddWithValue("corpusSha", corpusSha256);
        command.Parameters.AddWithValue("content", passage.Content);
        command.Parameters.AddWithValue("embedding", new Vector(embedding));
        command.Parameters.AddWithValue("model", options.Value.Model);
        command.Parameters.AddWithValue("digest", digest);
        command.Parameters.AddWithValue("profile", EmbeddingFormats.DocumentProfile);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
