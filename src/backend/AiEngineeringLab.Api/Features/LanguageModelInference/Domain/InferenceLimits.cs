namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>The bounds of the specification (LAB-008 "Inputs and parameters") and the fixed upstream options.</summary>
public static class InferenceLimits
{
    public const int MaxTextLength = 300;
    public const double MinTemperature = 0.1;
    public const double MaxTemperature = 1.0;
    public const long MinSeed = 0;
    public const long MaxSeed = int.MaxValue;
    public const int MinNewTokens = 1;
    public const int MaxNewTokens = 16;

    /// <summary>The seed sent for greedy selection; it has no effect at temperature 0.</summary>
    public const long GreedySeed = 42;

    public const int TopLogprobs = 5;
    public const int TopK = 20;
    public const double TopP = 0.95;
    public const double MinP = 0;
    public const double RepeatPenalty = 1;
    public const int ContextLength = 4096;

    public const long MaxRequestBodyBytes = 32 * 1024;
}
