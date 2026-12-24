using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;

/// <summary>The last successful build of one vector index: what was built, and how long CREATE INDEX took.</summary>
public sealed record IndexBuildResult(VectorIndex Index, double BuildMilliseconds);
