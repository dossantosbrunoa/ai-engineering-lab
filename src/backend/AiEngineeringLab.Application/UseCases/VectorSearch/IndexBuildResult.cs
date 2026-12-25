using AiEngineeringLab.Domain.VectorSearch;

namespace AiEngineeringLab.Application.UseCases.VectorSearch;

/// <summary>The last successful build of one vector index: what was built, and how long CREATE INDEX took.</summary>
public sealed record IndexBuildResult(VectorIndex Index, double BuildMilliseconds);
