using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>
/// What the page needs to know before a search. <c>Collection</c> is null when the database cannot be read;
/// <c>StoredCorpusMismatch</c> is true when the stored collection comes from another corpus.
/// </summary>
public sealed record StatusResult(
    bool DatabaseReachable,
    bool DatabasePrepared,
    CorpusLoadResult Corpus,
    StoredCollection? Collection,
    bool StoredCorpusMismatch,
    string Model,
    SeedProgress Seed,
    IReadOnlyList<ExampleSearch> Examples,
    string? ExamplesUnavailable);
