using AiEngineeringLab.Domain.VectorSearch;

namespace AiEngineeringLab.Application.UseCases.VectorSearch;

/// <summary>
/// The search of each chosen method. <c>ExactNeighbors</c> is the exact baseline used for recall: the first K, ordered by
/// distance and then by ID.
/// </summary>
public sealed record SearchResult(int K, int Records, IReadOnlyList<Neighbor> ExactNeighbors, IReadOnlyList<MethodResult> Methods);
