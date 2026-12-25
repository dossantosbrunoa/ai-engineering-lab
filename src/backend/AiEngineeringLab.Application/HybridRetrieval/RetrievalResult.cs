using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.HybridRetrieval;

/// <summary>
/// The three lists of one search, whole: every passage with a word of the text, the 20 nearest ones, and the fusion of
/// the first 20 of each. <c>Passages</c> is how many passages were searched.
/// </summary>
public sealed record RetrievalResult(
    StoredCollection Collection,
    int Passages,
    LexicalScoring Lexical,
    IReadOnlyList<NearestPassageResult> Vector,
    IReadOnlyList<HybridPassage> Hybrid,
    RetrievalTimings Timings);
