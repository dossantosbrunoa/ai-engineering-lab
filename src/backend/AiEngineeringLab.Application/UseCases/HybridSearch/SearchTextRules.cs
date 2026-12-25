using AiEngineeringLab.Domain.Text;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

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
        return Utf16Text.HasLoneSurrogate(text) ? HybridSearchErrorCodes.InvalidText : null;
    }
}
