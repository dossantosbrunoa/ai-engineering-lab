using AiEngineeringLab.Api.Features.HybridSearch.Application.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Api.Features.HybridSearch.Endpoints;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files.Results;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application;

/// <summary>
/// The stored collection as a whole: its state, whether a search can use it and which example searches fit it. Used by
/// the status and by the search. The SQL is in <see cref="CollectionRepository"/> and <see cref="PassagesRepository"/>.
/// </summary>
public sealed class CollectionRunner(CollectionRepository collectionRows, PassagesRepository passages, CorpusReader corpusReader)
{
    /// <summary>The collection row, the stored count and whether every stored row comes from its corpus and model digest.</summary>
    public async Task<StoredCollection> GetStoredAsync(CancellationToken cancellationToken)
    {
        var info = await collectionRows.GetAsync(cancellationToken);
        var count = await passages.CountAsync(cancellationToken);
        var consistent = info is not null && !await passages.AnyNotFromAsync(info.CorpusSha256, info.ModelDigest, cancellationToken);
        return new StoredCollection(info, count, consistent);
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
        if ((stored.Info is not null && !stored.Consistent) || (stored.Info is null && stored.StoredCount > 0))
        {
            return Outcome<StoredCollection>.Failure(HybridSearchErrorCodes.CorpusMismatch);
        }

        var expected = stored.Info?.ExpectedCount;
        if (expected is null)
        {
            // No loading has started yet, so the expected count comes from the corpus files; without them, say so.
            var corpusResult = await corpusReader.LoadAsync(cancellationToken);
            if (corpusResult.Corpus is not { } corpus) return new(null, HybridSearchErrors.Corpus(corpusResult));
            expected = corpus.Records.Count;
        }

        return Outcome<StoredCollection>.Failure(
            HybridSearchErrorCodes.CollectionIncomplete, parameters: new() { ["stored"] = stored.StoredCount, ["expected"] = expected });
    }

    /// <summary>
    /// The example searches the page may offer: only when the file is valid, the collection is complete, the file was
    /// judged for the stored corpus and every judged passage is stored. Otherwise the reason.
    /// </summary>
    public async Task<(IReadOnlyList<ExampleSummary> Examples, string? Unavailable)> GetUsableExamplesAsync(
        ExampleLoadResult examples, StoredCollection stored, CancellationToken cancellationToken)
    {
        if (examples.Set is not { } set) return ([], examples.Unavailable);
        if (!stored.Complete) return ([], ExamplesUnavailableReasons.CollectionNotReady);

        var storedIds = await passages.SourceIdsAsync(cancellationToken);
        var problem = CollectionRules.CheckExamples(set, stored.Info!.CorpusSha256, storedIds);
        return problem is null
            ? ([.. set.Examples.Select(example => new ExampleSummary(example.Id, example.Text, example.Language, example.Category))], null)
            : ([], problem);
    }
}
