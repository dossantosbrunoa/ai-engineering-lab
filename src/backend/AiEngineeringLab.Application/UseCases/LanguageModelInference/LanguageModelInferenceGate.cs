using AiEngineeringLab.Application.Concurrency;

namespace AiEngineeringLab.Application.UseCases.LanguageModelInference;

/// <summary>Lets one generation run at a time, including the first model load in Ollama (ADR-012).</summary>
public sealed class LanguageModelInferenceGate : OperationGate;
