using AiEngineeringLab.Api.Features.LanguageModelInference.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

namespace AiEngineeringLab.Api.Features.LanguageModelInference.Application.Interfaces;

/// <summary>What the lab needs from Ollama: the continuation of a text.</summary>
public interface ILanguageModelInferenceOllamaClient
{
    /// <summary>
    /// Generates a continuation of <paramref name="text"/> with these decoding settings: the answer, already checked,
    /// or a stable error code. The time limit comes from <paramref name="cancellationToken"/>, and a cancelled token
    /// surfaces as an exception, never as an error code.
    /// </summary>
    Task<OllamaGenerationResult> GenerateAsync(string text, InferenceSettings settings, CancellationToken cancellationToken);
}
