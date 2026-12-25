using AiEngineeringLab.Domain.LanguageModelInference;

namespace AiEngineeringLab.Application.UseCases.LanguageModelInference;

/// <summary>One run: what was asked, the settings sent, the model that answered and what it generated.</summary>
public sealed record LanguageModelInferenceResult(InferenceInput Input, InferenceSettings Settings, InferenceModel Model, InferenceTrace Trace);
