namespace AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure.Ollama.Results;

/// <summary>The installed digest and Ollama's answer, or a stable error code.</summary>
public sealed record OllamaGenerationResult(string? Digest, OllamaGenerateResponse? Response, string? ErrorCode)
{
    public static OllamaGenerationResult Failure(string errorCode) => new(null, null, errorCode);
}
