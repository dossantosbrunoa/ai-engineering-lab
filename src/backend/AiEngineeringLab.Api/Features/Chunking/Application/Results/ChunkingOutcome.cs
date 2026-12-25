using AiEngineeringLab.Api.Features.Chunking.Endpoints;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.Chunking.Application.Results;

/// <summary>The response, or the stable errors that explain why there is none.</summary>
public sealed record ChunkingOutcome(ChunkingResponse? Response, IReadOnlyList<LabError> Errors)
{
    public bool IsValid => Response is not null;
}
