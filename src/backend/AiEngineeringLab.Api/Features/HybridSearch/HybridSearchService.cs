using System.Diagnostics;
using Npgsql;
using Pgvector;

namespace AiEngineeringLab.Api.Features.HybridSearch;

/// <summary>
/// One search with the three methods over the same stored collection: lexical (BM25 in memory), exact vector search
/// (pgvector, cosine distance, no index) and hybrid (RRF of the first 20 of each). Every search runs the three: when
/// the embedding fails, the whole search fails, so no partial result is presented as a hybrid search.
/// </summary>
public sealed class HybridSearchService(
    HybridSearchDataSource database, HybridCollection collection, ExampleSearches exampleSearches, CorpusReader corpusReader)
{
    private sealed record Row(long Id, PassageSource Source, string Content);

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

    public async Task<Outcome<SearchResponse>> SearchAsync(SearchRequest request, CancellationToken cancellationToken)
    {
        var text = request.Text!;
        var k = request.K!.Value;

        // The collection must be complete, from one corpus and one model, and the model must not have changed.
        var stored = await collection.StoredAsync(cancellationToken);
        if (!stored.Complete)
        {
            // Stored rows from another corpus or model digest, or rows without the collection row that records them:
            // loading more would not make the collection usable.
            if ((stored.Info is not null && !stored.Consistent) || (stored.Info is null && stored.StoredCount > 0))
            {
                return Outcome<SearchResponse>.Failure(HybridSearchErrorCodes.CorpusMismatch);
            }

            var expected = stored.Info?.ExpectedCount;
            if (expected is null)
            {
                // No loading has started yet, so the expected count comes from the corpus files; without them, say so.
                var corpusResult = await corpusReader.LoadAsync(cancellationToken);
                if (corpusResult.Corpus is not { } corpus)
                {
                    return corpusResult.Reason is { } reason
                        ? Outcome<SearchResponse>.Failure(corpusResult.ErrorCode!, parameters: new() { ["reason"] = reason })
                        : Outcome<SearchResponse>.Failure(corpusResult.ErrorCode!);
                }

                expected = corpus.Records.Count;
            }

            return Outcome<SearchResponse>.Failure(
                HybridSearchErrorCodes.CollectionIncomplete, parameters: new() { ["stored"] = stored.StoredCount, ["expected"] = expected });
        }

        var modelError = await collection.CheckModelAsync(stored.Info!.ModelDigest, cancellationToken);
        if (modelError is not null) return new(null, modelError);

        // Lexical: reading the passages + extracting words + scoring + sorting.
        var watch = Stopwatch.StartNew();
        var passages = await ReadAllAsync(cancellationToken);
        var scoring = LexicalSearch.Score(
            text, [.. passages.Select(row => new LexicalPassage(row.Source.SourceId, row.Content))], HybridSearchLimits.K1, HybridSearchLimits.B);
        var lexicalMs = watch.Elapsed.TotalMilliseconds;

        // Embedding: the POST /api/embed call only.
        watch.Restart();
        var (embedding, embedError) = await collection.EmbedQueryAsync(text, cancellationToken);
        var embeddingMs = watch.Elapsed.TotalMilliseconds;
        if (embedError is not null) return new(null, embedError);

        // Vector: executing the SQL and reading its rows.
        watch.Restart();
        var vectorRows = await VectorAsync(new Vector(embedding!), Math.Max(k, HybridSearchLimits.Candidates), cancellationToken);
        var vectorMs = watch.Elapsed.TotalMilliseconds;

        // Fusion: the in-memory RRF step.
        watch.Restart();
        var lexicalIds = scoring.Ranked.Select(item => passages[item.Index].Source.SourceId).ToList();
        var vectorIds = vectorRows.Select(item => item.Row.Source.SourceId).ToList();
        var fused = ReciprocalRankFusion.Fuse(lexicalIds, vectorIds);
        var fusionMs = watch.Elapsed.TotalMilliseconds;

        var bySource = passages.ToDictionary(row => row.Source.SourceId, StringComparer.Ordinal);
        var lexical = scoring.Ranked.Take(k).Select((item, index) =>
        {
            var row = passages[item.Index];
            return new LexicalResult(index + 1, row.Id, row.Source.SourceId, row.Source, HybridCollection.TextStart(row.Content), item.Score, item.MatchedWords);
        }).ToList();
        var vector = vectorRows.Take(k).Select((item, index) =>
            new VectorResult(index + 1, item.Row.Id, item.Row.Source.SourceId, item.Row.Source, HybridCollection.TextStart(item.Row.Content), item.Distance)).ToList();
        var hybrid = fused.Take(k).Select((item, index) =>
        {
            var row = bySource[item.SourceId];
            return new HybridResult(index + 1, row.Id, item.SourceId, row.Source, HybridCollection.TextStart(row.Content), item.Score, item.LexicalRank, item.VectorRank);
        }).ToList();

        // The example file is read and checked on every search; it is never a reason for the search to fail.
        var examples = await exampleSearches.LoadAsync(cancellationToken);
        var (_, unavailable) = await collection.UsableExamplesAsync(examples, stored, cancellationToken);
        Evaluation? evaluation = null;
        if (unavailable is null && examples.File!.Examples.FirstOrDefault(example => string.Equals(example.Text, text, StringComparison.Ordinal)) is { } judged)
        {
            evaluation = Evaluate(judged, k, lexicalIds, vectorIds, [.. fused.Select(item => item.SourceId)]);
        }

        return Outcome<SearchResponse>.Success(new SearchResponse(
            k, passages.Count, HybridSearchLimits.Settings, HybridSearchOllamaClient.QueryProfile,
            new LexicalSection(scoring.SearchWords, scoring.NotInCollection, lexical),
            new VectorSection(vector),
            new HybridSection(hybrid),
            new SearchTimings(lexicalMs, embeddingMs, vectorMs, fusionMs),
            evaluation,
            unavailable));
    }

    /// <summary>The three measures of each method for a judged example; only grade 2 counts as relevant.</summary>
    public static Evaluation Evaluate(
        ExampleSearch example, int k, IReadOnlyList<string> lexical, IReadOnlyList<string> vector, IReadOnlyList<string> hybrid)
    {
        var relevant = example.Judgments.Where(judgment => judgment.Grade == 2).Select(judgment => judgment.SourceId).ToHashSet(StringComparer.Ordinal);
        return new Evaluation(example.Id, example.Judgments,
        [
            SearchMeasures.For(SearchMethods.Lexical, lexical, relevant, k),
            SearchMeasures.For(SearchMethods.Vector, vector, relevant, k),
            SearchMeasures.For(SearchMethods.Hybrid, hybrid, relevant, k),
        ]);
    }

    private async Task<List<Row>> ReadAllAsync(CancellationToken cancellationToken)
    {
        await using var command = database.DataSource.CreateCommand(LexicalSql);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<Row>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add(ReadRow(reader));
        return rows;
    }

    private async Task<List<(Row Row, double Distance)>> VectorAsync(Vector query, int limit, CancellationToken cancellationToken)
    {
        await using var command = database.DataSource.CreateCommand(VectorSql);
        command.Parameters.AddWithValue("query", query);
        command.Parameters.AddWithValue("limit", limit);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<(Row, double)>();
        while (await reader.ReadAsync(cancellationToken)) rows.Add((ReadRow(reader), reader.GetDouble(12)));
        return rows;
    }

    private static Row ReadRow(NpgsqlDataReader reader) => new(
        reader.GetInt64(0),
        new PassageSource(
            reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6),
            reader.GetInt32(7), reader.GetString(8), reader.GetString(9), reader.GetString(10)),
        reader.GetString(11));
}
