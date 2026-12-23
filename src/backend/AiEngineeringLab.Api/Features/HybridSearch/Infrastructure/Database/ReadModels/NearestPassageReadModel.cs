using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.ReadModels;

/// <summary>One stored passage found by the vector search, with its cosine distance to the search text.</summary>
public sealed record NearestPassageReadModel(long Id, PassageSource Source, string Content, double Distance);
