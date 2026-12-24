namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>What makes a search text valid: used for the learner's searches and for the example searches of the corpus.</summary>
public static class SearchTextRules
{
    /// <summary>In UTF-16 code units. The limit validated in LAB-003 for the same model, as in LAB-004.</summary>
    public const int MaxTextLength = 600;

    /// <summary>
    /// The error code of the first rule the text breaks, or null: it is required, has at most 600 UTF-16 code units, and
    /// is made of whole characters.
    /// </summary>
    public static string? Violation(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return HybridSearchErrorCodes.TextRequired;
        if (text.Length > MaxTextLength) return HybridSearchErrorCodes.TextTooLong;
        return HasLoneSurrogate(text) ? HybridSearchErrorCodes.InvalidText : null;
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
}
