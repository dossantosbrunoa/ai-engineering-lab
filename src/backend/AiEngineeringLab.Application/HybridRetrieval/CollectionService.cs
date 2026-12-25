using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.HybridRetrieval;

/// <summary>
/// The stored collection as a whole: its state, and whether a search can use it. Used by the loading, by the
/// search and by the status of a lab. The SQL is in <c>CollectionRepository</c> and <c>PassagesRepository</c>.
/// </summary>
public sealed class CollectionService(ICollectionRepository collectionRows, IPassagesRepository passages, ICorpusReader corpusReader)
{
    /// <summary>The collection row, the stored count and where the stored passages came from.</summary>
    public async Task<StoredCollection> GetStoredAsync(CancellationToken cancellationToken)
    {
        var info = await collectionRows.GetAsync(cancellationToken);
        var count = await passages.CountAsync(cancellationToken);
        var origins = await passages.OriginsAsync(cancellationToken);
        return new StoredCollection(
            info?.CorpusSha256, info?.ExpectedCount, info?.ModelTag, info?.ModelDigest, info?.EmbeddingProfile, count, origins);
    }

    /// <summary>
    /// The collection when a search can use it: complete, from one corpus and one model. Otherwise the error that says
    /// what is missing.
    /// </summary>
    public async Task<Outcome<StoredCollection>> GetCompleteAsync(CancellationToken cancellationToken)
    {
        var stored = await GetStoredAsync(cancellationToken);
        if (stored.Complete) return Outcome<StoredCollection>.Success(stored);

        // Stored rows from another corpus or model digest, or rows without the collection row that records them:
        // loading more would not make the collection usable.
        if (stored.MustBeReset)
        {
            return Outcome<StoredCollection>.Failure(HybridRetrievalErrorCodes.CorpusMismatch);
        }

        var expected = stored.ExpectedCount;
        if (expected is null)
        {
            // No loading has started yet, so the expected count comes from the corpus files; without them, say so.
            var corpusResult = await corpusReader.LoadAsync(cancellationToken);
            if (corpusResult.Corpus is not { } corpus) return Outcome<StoredCollection>.Failure(HybridRetrievalErrors.Corpus(corpusResult));
            expected = corpus.Passages.Count;
        }

        return Outcome<StoredCollection>.Failure(
            HybridRetrievalErrorCodes.CollectionIncomplete, parameters: new() { ["stored"] = stored.StoredCount, ["expected"] = expected });
    }
}
