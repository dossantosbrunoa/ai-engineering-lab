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
    int ContextLength)
{
    /// <summary>The seed sent for greedy selection; it has no effect at temperature 0.</summary>
    public const long GreedySeed = 42;

    /// <summary>
    /// The settings of one run, from a validated input: what the learner chose and the lab's fixed options (LAB-008
    /// "Inputs and parameters"). Greedy selection is temperature 0 (the sampler then keeps only the top token) with a
    /// fixed seed.
    /// </summary>
    public static InferenceSettings For(InferenceInput input)
    {
        var isSampling = input.Selection == InferenceInput.Sampling;
        return new InferenceSettings(
            Temperature: isSampling ? input.Temperature!.Value : 0,
            Seed: isSampling ? input.Seed!.Value : GreedySeed,
            MaxNewTokens: input.MaxNewTokens,
            TopLogprobs: 5,
            TopK: 20,
            TopP: 0.95,
            MinP: 0,
            RepeatPenalty: 1,
            ContextLength: 4096);
    }
}
