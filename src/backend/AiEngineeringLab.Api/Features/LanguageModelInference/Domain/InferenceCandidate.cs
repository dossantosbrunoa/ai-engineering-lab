namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>A token as Ollama reported it. <c>Probability</c> = exp(<c>LogProbability</c>), not rounded.</summary>
public sealed record InferenceCandidate(string Text, IReadOnlyList<int>? Bytes, double LogProbability, double Probability);
