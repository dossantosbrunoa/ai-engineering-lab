namespace AiEngineeringLab.Api.Features.Tokenization;

// HTTP JSON contracts for POST /api/labs/tokenization/run. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record TokenizationRequest(string? Text);

/// <summary>
/// One token of the encoded sequence, in order.
/// <c>Value</c> is the exact text of this token, or null when the token holds only part of a character
/// (for example one of the byte pieces of an emoji) and cannot be shown as text on its own.
/// </summary>
public sealed record TokenItem(int Index, int Id, string? Value);

public sealed record TokenizationMetrics(int TextLength, int TokenCount);

public sealed record TokenizationResponse(
    string Tokenizer,
    string Encoding,
    string CountingUnit,
    IReadOnlyList<TokenItem> Tokens,
    TokenizationMetrics Metrics);

/// <summary>A stable, machine-readable error. The frontend localizes it from Code and Parameters.</summary>
public sealed record TokenizationError(string Code, string? Field = null, IReadOnlyDictionary<string, object>? Parameters = null);

/// <summary>RFC 7807 problem details with a list of stable error codes.</summary>
public sealed record TokenizationProblem(string Type, string Title, int Status, IReadOnlyList<TokenizationError> Errors);

public static class TokenizationLimits
{
    /// <summary>An educational safeguard that bounds the number of rendered tokens, not a tokenizer or model limit.</summary>
    public const int MaxTextLength = 5_000;
    public const long MaxRequestBodyBytes = 1_048_576; // 1 MiB, the same transport limit as LAB-001.
}

public static class TokenizationErrorCodes
{
    public const string InvalidRequest = "INVALID_REQUEST";
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string InvalidUnicode = "INVALID_UNICODE";
    public const string TokenizationFailed = "TOKENIZATION_FAILED";
}
