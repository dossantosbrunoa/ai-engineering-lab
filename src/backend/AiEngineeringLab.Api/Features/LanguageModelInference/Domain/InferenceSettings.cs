namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>The values actually sent to Ollama, so every result shows the settings it was produced with.</summary>
public sealed record InferenceSettings(
    double Temperature,
    long Seed,
    int MaxNewTokens,
    int TopLogprobs,
    int TopK,
    double TopP,
    double MinP,
    double RepeatPenalty,
    int ContextLength);
