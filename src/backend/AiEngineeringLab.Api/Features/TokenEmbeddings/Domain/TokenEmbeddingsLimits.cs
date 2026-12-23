namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

public static class TokenEmbeddingsLimits
{
    /// <summary>Raw text bound per sentence, checked before tokenization (UTF-16 code units).</summary>
    public const int MaxTextLength = 400;

    /// <summary>Token bound per sentence, checked after tokenization. The input is never truncated.</summary>
    public const int MaxTokens = 32;

    /// <summary>Numbers of each table row shown in the comparison of table rows.</summary>
    public const int PreviewLength = 8;

    /// <summary>Last numbers of each table row, shown after the preview so both ends of the row are visible.</summary>
    public const int TailLength = 3;

    public const long MaxRequestBodyBytes = 1024 * 1024;
}
