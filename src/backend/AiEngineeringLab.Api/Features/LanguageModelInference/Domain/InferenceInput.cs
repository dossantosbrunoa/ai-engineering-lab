namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>The request after validation. For greedy selection, temperature and seed are null.</summary>
public sealed record InferenceInput(string Text, string Selection, double? Temperature, long? Seed, int MaxNewTokens)
{
    // How the next token is chosen (Selection).
    public const string Greedy = "greedy";
    public const string Sampling = "sampling";
}
