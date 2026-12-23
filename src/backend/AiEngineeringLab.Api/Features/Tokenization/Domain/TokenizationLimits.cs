namespace AiEngineeringLab.Api.Features.Tokenization.Domain;

public static class TokenizationLimits
{
    /// <summary>An educational safeguard that bounds the number of rendered tokens, not a tokenizer or model limit.</summary>
    public const int MaxTextLength = 5_000;
    public const long MaxRequestBodyBytes = 1_048_576; // 1 MiB, the same transport limit as LAB-001.
}
