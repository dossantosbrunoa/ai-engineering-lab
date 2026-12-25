using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.HybridRetrieval;

/// <summary>One stored passage found by the vector search, with its cosine distance to the search text.</summary>
public sealed record NearestPassageResult(CorpusPassage Passage, double Distance);
