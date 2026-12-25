using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>
/// The three lists of one search, each with at most K passages. <c>SearchWords</c> are the distinct words of the search
/// text; <c>NotInCollection</c> those that no stored passage contains. <c>Evaluation</c> is present only when the text
/// equals a judged example.
/// </summary>
public sealed record SearchResult(
    int K,
    int Passages,
    IReadOnlyList<string> SearchWords,
    IReadOnlyList<string> NotInCollection,
    IReadOnlyList<ScoredPassage> Lexical,
    IReadOnlyList<NearestPassageResult> Vector,
    IReadOnlyList<HybridPassage> Hybrid,
    RetrievalTimings Timings,
    Evaluation? Evaluation,
    string? ExamplesUnavailable);
