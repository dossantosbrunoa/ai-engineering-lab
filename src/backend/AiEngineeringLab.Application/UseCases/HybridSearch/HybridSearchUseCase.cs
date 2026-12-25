using System.Diagnostics;
using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Domain.HybridSearch;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>
/// One search with the three methods over the same stored collection: lexical (BM25 in memory), exact vector search
/// (pgvector, cosine distance, no index) and hybrid (RRF of the first 20 of each). Every search runs the three: when
/// the embedding fails, the whole search fails, so no partial result is presented as a hybrid search. The SQL of both
/// reads is in <c>PassagesRepository</c>; each measured time includes only its own step.
/// </summary>
public sealed class HybridSearchUseCase(
    IHybridSearchDatabase database,
    IPassagesRepository passageRows,
    CollectionService collection,
    IExampleSearchesReader exampleSearches,
    IHybridSearchOllamaClient ollama,
    IOptions<HybridSearchSettings> settings)
{
    public async Task<Outcome<SearchResult>> SearchAsync(SearchInput input, CancellationToken cancellationToken)
    {
        var text = input.Text!;
        var k = input.K!.Value;

        if (!await database.IsPreparedAsync(cancellationToken)) return Outcome<SearchResult>.Failure(HybridSearchErrorCodes.DatabaseNotPrepared);

        // The collection must be complete, from one corpus and one model, and the model must not have changed.
        var complete = await collection.GetCompleteAsync(cancellationToken);
        if (complete.Value is not { } stored) return Outcome<SearchResult>.Failure(complete.Errors);

        var modelError = await CheckModelAsync(stored, cancellationToken);
        if (modelError is not null) return Outcome<SearchResult>.Failure(modelError);

        // Lexical: reading the passages + extracting words + scoring + sorting.
        var watch = Stopwatch.StartNew();
        var passages = await passageRows.ReadAllAsync(cancellationToken);
        var scoring = LexicalSearch.Score(text, passages, LexicalSearch.K1, LexicalSearch.B);
        var lexicalMs = watch.Elapsed.TotalMilliseconds;

        // Embedding: the POST /api/embed call only.
        watch.Restart();
        var (embedding, embedError) = await EmbedQueryAsync(text, cancellationToken);
        var embeddingMs = watch.Elapsed.TotalMilliseconds;
        if (embedError is not null) return Outcome<SearchResult>.Failure(embedError);

        // Vector: executing the SQL and reading its rows.
        watch.Restart();
        var vectorRows = await passageRows.NearestAsync(embedding!, Math.Max(k, ReciprocalRankFusion.Candidates), cancellationToken);
        var vectorMs = watch.Elapsed.TotalMilliseconds;

        // Fusion: the in-memory RRF step.
        watch.Restart();
        var lexicalIds = scoring.Ranked.Select(item => item.Passage.SourceId).ToList();
        var vectorIds = vectorRows.Select(item => item.Passage.SourceId).ToList();
        var fused = ReciprocalRankFusion.Fuse(lexicalIds, vectorIds);
        var fusionMs = watch.Elapsed.TotalMilliseconds;

        var bySource = passages.ToDictionary(passage => passage.SourceId, StringComparer.Ordinal);
        var hybrid = fused.Take(k).Select(item => new HybridPassage(bySource[item.SourceId], item)).ToList();

        // The example file is read and checked on every search; it is never a reason for the search to fail.
        var examples = await exampleSearches.LoadAsync(cancellationToken);
        var (_, unavailable) = await collection.GetUsableExamplesAsync(examples, stored, cancellationToken);
        Evaluation? evaluation = null;
        if (unavailable is null && examples.Set!.Examples.FirstOrDefault(example => string.Equals(example.Text, text, StringComparison.Ordinal)) is { } judged)
        {
            evaluation = new Evaluation(judged, judged.Evaluate(k, lexicalIds, vectorIds, [.. fused.Select(item => item.SourceId)]));
        }

        return Outcome<SearchResult>.Success(new SearchResult(
            k, passages.Count, scoring.SearchWords, scoring.NotInCollection, [.. scoring.Ranked.Take(k)], [.. vectorRows.Take(k)], hybrid,
            new SearchTimings(lexicalMs, embeddingMs, vectorMs, fusionMs),
            evaluation,
            unavailable));
    }

    /// <summary>
    /// Checks the current model digest against the collection's. Done before the search embeds its text, outside the
    /// measured embedding time, so the text and the passages are compared in the same vector space.
    /// </summary>
    private async Task<LabError?> CheckModelAsync(StoredCollection stored, CancellationToken cancellationToken)
    {
        var current = await ollama.GetModelDigestAsync(cancellationToken);
        if (current.ErrorCode is { } error) return HybridSearchErrors.Ollama(error, settings.Value.Model);
        return stored.AcceptsModel(current.Digest) ? null : HybridSearchErrors.ModelChanged(stored.ModelDigest!, current.Digest!);
    }

    /// <summary>Embeds the learner's search text, unchanged, with the query profile; it is never stored.</summary>
    private async Task<(float[]? Embedding, LabError? Error)> EmbedQueryAsync(string text, CancellationToken cancellationToken)
    {
        var result = await ollama.EmbedQueryAsync(text, cancellationToken);
        return result.ErrorCode is { } error ? (null, HybridSearchErrors.Ollama(error, settings.Value.Model)) : (result.Embeddings![0], null);
    }
}
