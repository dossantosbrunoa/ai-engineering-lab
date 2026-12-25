using System.Diagnostics;
using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Domain.HybridSearch;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Application.HybridRetrieval;

/// <summary>
/// One hybrid search of the stored collection: lexical (BM25 in memory), exact vector search (pgvector, cosine distance,
/// no index) and the fusion of both (RRF of the first 20 of each). Every search runs the three: when the embedding fails,
/// the whole search fails, so no partial result is presented as a hybrid search. The result has whole passages and
/// complete lists; whoever calls it decides how many to use. The SQL of both reads is in <c>PassagesRepository</c>; each
/// measured time includes only its own step.
/// </summary>
public sealed class HybridRetrievalService(
    IHybridSearchDatabase database,
    IPassagesRepository passageRows,
    CollectionService collection,
    IHybridSearchOllamaClient ollama,
    IOptions<HybridRetrievalSettings> settings)
{
    /// <summary>
    /// Searches with a text that the caller has already validated. The caller holds the <see cref="HybridRetrievalGate"/>, so
    /// the collection does not change during the search. The text is never stored or logged.
    /// </summary>
    public async Task<Outcome<RetrievalResult>> SearchAsync(string text, CancellationToken cancellationToken)
    {
        if (!await database.IsPreparedAsync(cancellationToken)) return Outcome<RetrievalResult>.Failure(HybridRetrievalErrorCodes.DatabaseNotPrepared);

        // The collection must be complete, from one corpus and one model, and the model must not have changed.
        var complete = await collection.GetCompleteAsync(cancellationToken);
        if (complete.Value is not { } stored) return Outcome<RetrievalResult>.Failure(complete.Errors);

        var modelError = await CheckModelAsync(stored, cancellationToken);
        if (modelError is not null) return Outcome<RetrievalResult>.Failure(modelError);

        // Lexical: reading the passages + extracting words + scoring + sorting.
        var watch = Stopwatch.StartNew();
        var passages = await passageRows.ReadAllAsync(cancellationToken);
        var scoring = LexicalSearch.Score(text, passages, LexicalSearch.K1, LexicalSearch.B);
        var lexicalMs = watch.Elapsed.TotalMilliseconds;

        // Embedding: the POST /api/embed call only.
        watch.Restart();
        var (embedding, embedError) = await EmbedQueryAsync(text, cancellationToken);
        var embeddingMs = watch.Elapsed.TotalMilliseconds;
        if (embedError is not null) return Outcome<RetrievalResult>.Failure(embedError);

        // Vector: executing the SQL and reading its rows.
        watch.Restart();
        var vectorRows = await passageRows.NearestAsync(embedding!, ReciprocalRankFusion.Candidates, cancellationToken);
        var vectorMs = watch.Elapsed.TotalMilliseconds;

        // Fusion: the in-memory RRF step.
        watch.Restart();
        var lexicalIds = scoring.Ranked.Select(item => item.Passage.SourceId).ToList();
        var vectorIds = vectorRows.Select(item => item.Passage.SourceId).ToList();
        var fused = ReciprocalRankFusion.Fuse(lexicalIds, vectorIds);
        var fusionMs = watch.Elapsed.TotalMilliseconds;

        var bySource = passages.ToDictionary(passage => passage.SourceId, StringComparer.Ordinal);
        var hybrid = fused.Select(item => new HybridPassage(bySource[item.SourceId], item)).ToList();

        return Outcome<RetrievalResult>.Success(new RetrievalResult(
            stored, passages.Count, scoring, vectorRows, hybrid, new RetrievalTimings(lexicalMs, embeddingMs, vectorMs, fusionMs)));
    }

    /// <summary>
    /// Checks the current model digest against the collection's. Done before the search embeds its text, outside the
    /// measured embedding time, so the text and the passages are compared in the same vector space.
    /// </summary>
    private async Task<LabError?> CheckModelAsync(StoredCollection stored, CancellationToken cancellationToken)
    {
        var current = await ollama.GetModelDigestAsync(cancellationToken);
        if (current.ErrorCode is { } error) return HybridRetrievalErrors.Ollama(error, settings.Value.Model);
        return stored.AcceptsModel(current.Digest) ? null : HybridRetrievalErrors.ModelChanged(stored.ModelDigest!, current.Digest!);
    }

    /// <summary>Embeds the search text, unchanged, with the query profile; it is never stored.</summary>
    private async Task<(float[]? Embedding, LabError? Error)> EmbedQueryAsync(string text, CancellationToken cancellationToken)
    {
        var result = await ollama.EmbedQueryAsync(text, cancellationToken);
        return result.ErrorCode is { } error ? (null, HybridRetrievalErrors.Ollama(error, settings.Value.Model)) : (result.Embeddings![0], null);
    }
}
