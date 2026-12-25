using AiEngineeringLab.Domain.Text;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Application.UseCases.TextEmbeddings;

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

    public static IReadOnlyList<LabError> Validate(TextEmbeddingsInput input)
    {
        var errors = new List<LabError>();
        if (ValidateText(input.TextA, "textA") is { } errorA) errors.Add(errorA);
        if (ValidateText(input.TextB, "textB") is { } errorB) errors.Add(errorB);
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

        return Utf16Text.HasLoneSurrogate(text) ? new(TextEmbeddingsErrorCodes.InvalidText, field) : null;
    }
}
