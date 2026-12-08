using AiEngineeringLab.Api.Http;

namespace AiEngineeringLab.Api.Features.HybridSearch;

/// <summary>
/// Checks each search request before anything touches the database or Ollama (LAB-004's rules). The text is never
/// changed: no trimming, normalization or translation.
/// </summary>
public static class HybridSearchValidator
{
    /// <summary>The search text: required, at most 600 UTF-16 code units, and made of whole characters.</summary>
    public static IReadOnlyList<LabError> ValidateText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [new(HybridSearchErrorCodes.TextRequired, "text")];

        if (text.Length > HybridSearchLimits.MaxTextLength)
        {
            return [new(HybridSearchErrorCodes.TextTooLong, "text", Parameters(("maxLength", HybridSearchLimits.MaxTextLength), ("actual", text.Length)))];
        }

        return HasLoneSurrogate(text) ? [new(HybridSearchErrorCodes.InvalidText, "text")] : [];
    }

    public static IReadOnlyList<LabError> ValidateSearch(SearchRequest request)
    {
        var errors = new List<LabError>(ValidateText(request.Text));
        if (request.K is not { } k || !HybridSearchLimits.AllowedK.Contains(k))
        {
            errors.Add(new(HybridSearchErrorCodes.KOutOfRange, "k", Parameters(("allowed", HybridSearchLimits.AllowedK))));
        }

        return errors;
    }

    /// <summary>True when the text has half of a UTF-16 pair without its other half, which is not a character.</summary>
    public static bool HasLoneSurrogate(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                i++;
                continue;
            }

            if (char.IsSurrogate(text[i])) return true;
        }

        return false;
    }

    private static Dictionary<string, object> Parameters(params (string Key, object Value)[] values) =>
        values.ToDictionary(value => value.Key, value => value.Value);
}
