using System.Diagnostics;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Api.Features.HybridSearch.Endpoints;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Ollama;
using AiEngineeringLab.Api.Http;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application;

/// <summary>
/// One search with the three methods over the same stored collection: lexical (BM25 in memory), exact vector search
/// (pgvector, cosine distance, no index) and hybrid (RRF of the first 20 of each). Every search runs the three: when
/// the embedding fails, the whole search fails, so no partial result is presented as a hybrid search. The SQL of both
/// reads is in <see cref="PassagesRepository"/>; each measured time includes only its own step.
/// </summary>
public sealed class HybridSearchRunner(
    HybridSearchDatabase database,
    PassagesRepository passageRows,
    CollectionRunner collection,
    ExampleSearchesReader exampleSearches,
    HybridSearchOllamaClient ollama,
    IOptions<HybridSearchOptions> options)
{
    public async Task<Outcome<SearchResponse>> SearchAsync(SearchRequest request, CancellationToken cancellationToken)
    {
        var text = request.Text!;
        var k = request.K!.Value;

        if (!await database.IsPreparedAsync(cancellationToken)) return Outcome<SearchResponse>.Failure(HybridSearchErrorCodes.DatabaseNotPrepared);

        // The collection must be complete, from one corpus and one model, and the model must not have changed.
        var complete = await collection.GetCompleteAsync(cancellationToken);
        if (complete.Value is not { } stored) return new(null, complete.Error);

        var modelError = await CheckModelAsync(stored.Info!.ModelDigest, cancellationToken);
        if (modelError is not null) return new(null, modelError);

        // Lexical: reading the passages + extracting words + scoring + sorting.
        var watch = Stopwatch.StartNew();
        var passages = await passageRows.ReadAllAsync(cancellationToken);
        var scoring = LexicalSearch.Score(
            text, [.. passages.Select(row => new LexicalPassage(row.Source.SourceId, row.Content))], HybridSearchLimits.K1, HybridSearchLimits.B);
        var lexicalMs = watch.Elapsed.TotalMilliseconds;

        // Embedding: the POST /api/embed call only.
        watch.Restart();
        var (embedding, embedError) = await EmbedQueryAsync(text, cancellationToken);
        var embeddingMs = watch.Elapsed.TotalMilliseconds;
        if (embedError is not null) return new(null, embedError);

        // Vector: executing the SQL and reading its rows.
        watch.Restart();
        var vectorRows = await passageRows.NearestAsync(embedding!, Math.Max(k, HybridSearchLimits.Candidates), cancellationToken);
        var vectorMs = watch.Elapsed.TotalMilliseconds;

        // Fusion: the in-memory RRF step.
        watch.Restart();
        var lexicalIds = scoring.Ranked.Select(item => passages[item.Index].Source.SourceId).ToList();
        var vectorIds = vectorRows.Select(item => item.Source.SourceId).ToList();
        var fused = ReciprocalRankFusion.Fuse(lexicalIds, vectorIds);
        var fusionMs = watch.Elapsed.TotalMilliseconds;

        var bySource = passages.ToDictionary(row => row.Source.SourceId, StringComparer.Ordinal);
        var lexical = scoring.Ranked.Take(k).Select((item, index) =>
        {
            var row = passages[item.Index];
            return new LexicalResult(index + 1, row.Id, row.Source.SourceId, row.Source, PassageText.Start(row.Content), item.Score, item.MatchedWords);
        }).ToList();
        var vector = vectorRows.Take(k).Select((item, index) =>
            new VectorResult(index + 1, item.Id, item.Source.SourceId, item.Source, PassageText.Start(item.Content), item.Distance)).ToList();
        var hybrid = fused.Take(k).Select((item, index) =>
        {
            var row = bySource[item.SourceId];
            return new HybridResult(index + 1, row.Id, item.SourceId, row.Source, PassageText.Start(row.Content), item.Score, item.LexicalRank, item.VectorRank);
        }).ToList();

        // The example file is read and checked on every search; it is never a reason for the search to fail.
        var examples = await exampleSearches.LoadAsync(cancellationToken);
        var (_, unavailable) = await collection.GetUsableExamplesAsync(examples, stored, cancellationToken);
        Evaluation? evaluation = null;
        if (unavailable is null && examples.Set!.Examples.FirstOrDefault(example => string.Equals(example.Text, text, StringComparison.Ordinal)) is { } judged)
        {
            evaluation = Evaluate(judged, k, lexicalIds, vectorIds, [.. fused.Select(item => item.SourceId)]);
        }

        return Outcome<SearchResponse>.Success(new SearchResponse(
            k, passages.Count, HybridSearchLimits.Settings, EmbeddingFormats.QueryProfile,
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
        var relevant = SearchMeasures.Relevant(example.Judgments);
        return new Evaluation(example.Id, example.Judgments,
        [
            SearchMeasures.For(SearchMethods.Lexical, lexical, relevant, k),
            SearchMeasures.For(SearchMethods.Vector, vector, relevant, k),
            SearchMeasures.For(SearchMethods.Hybrid, hybrid, relevant, k),
        ]);
    }

    /// <summary>
    /// Checks the current model digest against the collection's. Done before the search embeds its text, outside the
    /// measured embedding time, so the text and the passages are compared in the same vector space.
    /// </summary>
    private async Task<LabError?> CheckModelAsync(string storedDigest, CancellationToken cancellationToken)
    {
        var current = await ollama.GetModelDigestAsync(cancellationToken);
        if (current.ErrorCode is { } error) return HybridSearchErrors.Ollama(error, options.Value.Model);
        return ModelDigest.Matches(storedDigest, current.Digest) ? null : HybridSearchErrors.ModelChanged(storedDigest, current.Digest!);
    }

    /// <summary>Embeds the learner's search text, unchanged, with the query profile; it is never stored.</summary>
    private async Task<(float[]? Embedding, LabError? Error)> EmbedQueryAsync(string text, CancellationToken cancellationToken)
    {
        var result = await ollama.EmbedQueryAsync(text, cancellationToken);
        return result.ErrorCode is { } error ? (null, HybridSearchErrors.Ollama(error, options.Value.Model)) : (result.Embeddings![0], null);
    }
}
