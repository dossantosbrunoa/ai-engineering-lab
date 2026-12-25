using AiEngineeringLab.Api.Features.Tokenization.Domain;
using AiEngineeringLab.Api.Features.Tokenization.Endpoints;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.Tokenization.Application;

/// <summary>
/// Validates a tokenization request. Unlike LAB-001, text with only spaces or line breaks is valid:
/// whitespace is part of what this lab shows. Only missing or empty text is rejected.
/// </summary>
public static class TokenizationValidator
{
    /// <summary>An educational safeguard that bounds the number of rendered tokens, not a tokenizer or model limit.</summary>
    public const int MaxTextLength = 5_000;

    public static IReadOnlyList<LabError> Validate(TokenizationRequest request)
    {
        var text = request.Text;

        if (string.IsNullOrEmpty(text))
        {
            return [new(TokenizationErrorCodes.TextRequired, "text")];
        }

        if (text.Length > MaxTextLength)
        {
            return [new(TokenizationErrorCodes.TextTooLong, "text", new Dictionary<string, object>
            {
                ["max"] = MaxTextLength,
                ["actual"] = text.Length,
            })];
        }

        // A lone surrogate (half of a UTF-16 pair) is not a character and cannot be encoded as UTF-8.
        if (!IsWellFormedUtf16(text))
        {
            return [new(TokenizationErrorCodes.InvalidUnicode, "text")];
        }

        return [];
    }

    public static bool IsWellFormedUtf16(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                i++; // A valid pair.
                continue;
            }

            if (char.IsSurrogate(text[i])) return false;
        }

        return true;
    }
}
