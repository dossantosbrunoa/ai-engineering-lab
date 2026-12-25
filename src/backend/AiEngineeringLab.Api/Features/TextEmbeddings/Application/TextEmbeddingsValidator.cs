using AiEngineeringLab.Api.Features.TextEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TextEmbeddings.Endpoints;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.TextEmbeddings.Application;

/// <summary>
/// Validates both texts and returns every problem at once: at most one error per text, TextA first.
/// The texts are never changed: no trimming, normalization or translation.
/// </summary>
public static class TextEmbeddingsValidator
{
    /// <summary>
    /// Chosen so that even text made only of rare characters fits the model's 2K input limit, so the
    /// lab never needs to explain how the model splits text (see the LAB-003 specification).
    /// </summary>
    public const int MaxTextLength = 600;

    public static IReadOnlyList<LabError> Validate(TextEmbeddingsRequest request)
    {
        var errors = new List<LabError>();
        if (ValidateText(request.TextA, "textA") is { } errorA) errors.Add(errorA);
        if (ValidateText(request.TextB, "textB") is { } errorB) errors.Add(errorB);
        return errors;
    }

    private static LabError? ValidateText(string? text, string field)
    {
        if (string.IsNullOrWhiteSpace(text)) return new(TextEmbeddingsErrorCodes.TextRequired, field);

        if (text.Length > MaxTextLength)
        {
            return new(TextEmbeddingsErrorCodes.TextTooLong, field, new Dictionary<string, object>
            {
                ["maxLength"] = MaxTextLength,
                ["actual"] = text.Length,
            });
        }

        return HasLoneSurrogate(text) ? new(TextEmbeddingsErrorCodes.InvalidText, field) : null;
    }

    /// <summary>True when the text has half of a UTF-16 pair without its other half, which is not a character.</summary>
    public static bool HasLoneSurrogate(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                i++; // A valid pair.
                continue;
            }

            if (char.IsSurrogate(text[i])) return true;
        }

        return false;
    }
}
