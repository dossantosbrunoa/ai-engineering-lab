using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>One stored passage found by the vector search, with its cosine distance to the search text.</summary>
public sealed record NearestPassageResult(CorpusPassage Passage, double Distance);
