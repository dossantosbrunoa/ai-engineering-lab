using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;

/// <summary>One stored passage found by the vector search, with its cosine distance to the search text.</summary>
public sealed record NearestPassageResult(CorpusPassage Passage, double Distance);
