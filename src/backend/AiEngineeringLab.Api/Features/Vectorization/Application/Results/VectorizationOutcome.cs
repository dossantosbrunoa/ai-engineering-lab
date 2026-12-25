using AiEngineeringLab.Api.Features.Vectorization.Endpoints;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.Vectorization.Application.Results;

/// <summary>The response, or the stable errors that explain why there is none.</summary>
public sealed record VectorizationOutcome(VectorizationResponse? Response, IReadOnlyList<LabError> Errors)
{
    public bool IsValid => Response is not null;
}
