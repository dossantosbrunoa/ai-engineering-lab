using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

namespace AiEngineeringLab.Api.Features.LanguageModelInference.Application.Interfaces.Results;

/// <summary>The installed digest and what Ollama generated, already checked, or a stable error code.</summary>
public sealed record OllamaGenerationResult(string? ErrorCode, string? Digest, InferenceTrace? Trace)
{
    public static OllamaGenerationResult Failure(string errorCode) => new(errorCode, null, null);
}
