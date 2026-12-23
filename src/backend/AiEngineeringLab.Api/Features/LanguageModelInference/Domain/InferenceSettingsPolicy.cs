namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>
/// The decoding settings of one run, from a validated input: what the learner chose and the lab's fixed options. The
/// Ollama client sends them as they are, and the trace reports them.
/// </summary>
public static class InferenceSettingsPolicy
{
    /// <summary>Greedy selection is temperature 0 (the sampler then keeps only the top token) with a fixed seed.</summary>
    public static InferenceSettings Effective(InferenceInput input) => new(
        input.Selection == InferenceSelections.Sampling ? input.Temperature!.Value : 0,
        input.Selection == InferenceSelections.Sampling ? input.Seed!.Value : InferenceLimits.GreedySeed,
        input.MaxNewTokens,
        InferenceLimits.TopLogprobs,
        InferenceLimits.TopK,
        InferenceLimits.TopP,
        InferenceLimits.MinP,
        InferenceLimits.RepeatPenalty,
        InferenceLimits.ContextLength);
}
