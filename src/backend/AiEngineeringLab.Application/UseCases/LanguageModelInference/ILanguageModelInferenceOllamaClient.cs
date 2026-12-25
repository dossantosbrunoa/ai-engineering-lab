using AiEngineeringLab.Domain.LanguageModelInference;

namespace AiEngineeringLab.Application.UseCases.LanguageModelInference;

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
