namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

public static class PassageText
{
    /// <summary>The first characters of a passage, never ending in the middle of a surrogate pair.</summary>
    public static string Start(string content)
    {
        if (content.Length <= HybridSearchLimits.TextStartLength) return content;
        var length = char.IsHighSurrogate(content[HybridSearchLimits.TextStartLength - 1])
            ? HybridSearchLimits.TextStartLength - 1
            : HybridSearchLimits.TextStartLength;
        return content[..length];
    }
}
