using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;

namespace AiEngineeringLab.Api.Features.LanguageModelInference.Application.Results;

/// <summary>The response, or the stable error code to send back.</summary>
public sealed record LanguageModelInferenceOutcome(LanguageModelInferenceResponse? Response, string? ErrorCode);
