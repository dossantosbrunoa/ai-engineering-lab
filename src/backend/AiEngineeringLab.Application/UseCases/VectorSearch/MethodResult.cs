using AiEngineeringLab.Domain.VectorSearch;

namespace AiEngineeringLab.Application.UseCases.VectorSearch;

/// <summary>
/// The search of one method and its comparison with the exact one. Recall is null for exact search and when the
/// requested index was not used.
/// </summary>
public sealed record MethodResult(
    SearchRun Run, double? Recall, IReadOnlyList<long> MissedExactIds, bool BoundaryTie, IReadOnlyDictionary<string, int> Settings);
