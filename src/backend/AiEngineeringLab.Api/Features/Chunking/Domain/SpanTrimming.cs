namespace AiEngineeringLab.Api.Features.Chunking.Domain;

internal static class SpanTrimming
{
    /// <summary>Adds text[start..end) without leading/trailing whitespace; skips it when nothing is left.</summary>
    public static void AddTrimmed(string text, int start, int end, List<SourceSpan> spans)
    {
        while (start < end && char.IsWhiteSpace(text[start])) start++;
        while (end > start && char.IsWhiteSpace(text[end - 1])) end--;

        if (end > start) spans.Add(new SourceSpan(start, end));
    }
}
