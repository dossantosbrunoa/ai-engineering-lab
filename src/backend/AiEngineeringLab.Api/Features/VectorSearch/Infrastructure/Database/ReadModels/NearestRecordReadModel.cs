using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.ReadModels;

/// <summary>One stored passage found by a search, with its cosine distance to the search text.</summary>
public sealed record NearestRecordReadModel(long Id, string Kind, string Content, RecordSource? Source, double Distance);
