using AiEngineeringLab.Api.Features.Tokenization.Endpoints;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.Tokenization.Application.Results;

/// <summary>The response, or the stable errors that explain why there is none.</summary>
public sealed record TokenizationOutcome(TokenizationResponse? Response, IReadOnlyList<LabError> Errors)
{
    public bool IsValid => Response is not null;
}
