using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>Which example searches fit the stored collection. Used by the status and by the search.</summary>
public sealed class UsableExamplesService(IPassagesRepository passages)
{
    /// <summary>
    /// The example searches the page may offer: only when the file is valid, the collection is complete, the file was
    /// judged for the stored corpus and every judged passage is stored. Otherwise the reason.
    /// </summary>
    public async Task<(IReadOnlyList<ExampleSearch> Examples, string? Unavailable)> GetAsync(
        ExampleLoadResult examples, StoredCollection stored, CancellationToken cancellationToken)
    {
        if (examples.Set is not { } set) return ([], examples.Unavailable);
        if (!stored.Complete) return ([], ExampleSearchSet.CollectionNotReady);

        var storedIds = await passages.SourceIdsAsync(cancellationToken);
        var problem = set.ProblemWith(stored.CorpusSha256!, storedIds);
        return problem is null
            ? (set.Examples, null)
            : ([], problem);
    }
}
