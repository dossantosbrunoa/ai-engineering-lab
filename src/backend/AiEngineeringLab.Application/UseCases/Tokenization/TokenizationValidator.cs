using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Domain.Text;

namespace AiEngineeringLab.Application.UseCases.Tokenization;

/// <summary>
/// Validates the input. Unlike LAB-001, text with only spaces or line breaks is valid:
/// whitespace is part of what this lab shows. Only missing or empty text is rejected.
/// </summary>
public static class TokenizationValidator
{
    /// <summary>An educational safeguard that bounds the number of rendered tokens, not a tokenizer or model limit.</summary>
    public const int MaxTextLength = 5_000;

    public static IReadOnlyList<LabError> Validate(TokenizationInput input)
    {
        var text = input.Text;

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
        if (Utf16Text.HasLoneSurrogate(text))
        {
            return [new(TokenizationErrorCodes.InvalidUnicode, "text")];
        }

        return [];
    }
}
