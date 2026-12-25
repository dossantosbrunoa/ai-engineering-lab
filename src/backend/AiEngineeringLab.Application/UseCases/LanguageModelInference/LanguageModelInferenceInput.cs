namespace AiEngineeringLab.Application.UseCases.LanguageModelInference;

/// <summary>
/// What the learner sent, not checked yet. <see cref="LanguageModelInferenceValidator"/> turns it into the
/// <see cref="Domain.LanguageModelInference.InferenceInput"/> of a run.
/// </summary>
public sealed record LanguageModelInferenceInput(string? Text, string? Selection, double? Temperature, long? Seed, int? MaxNewTokens);
