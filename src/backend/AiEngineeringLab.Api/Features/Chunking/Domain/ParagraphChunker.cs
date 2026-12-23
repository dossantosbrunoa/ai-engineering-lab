using System.Text.RegularExpressions;

namespace AiEngineeringLab.Api.Features.Chunking.Domain;

/// <summary>
/// Cuts the text at blank lines. A blank line is a line that is empty or contains only spaces or tabs.
/// Each paragraph is trimmed; the whitespace between paragraphs belongs to no chunk.
/// Paragraphs are never split or merged, so a long paragraph stays one long chunk.
/// </summary>
public static partial class ParagraphChunker
{
    // A line break, followed by one or more lines that contain only spaces/tabs.
    [GeneratedRegex(@"\r?\n(?:[ \t]*\r?\n)+", RegexOptions.CultureInvariant)]
    private static partial Regex ParagraphSeparator();

    public static IReadOnlyList<SourceSpan> Split(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var spans = new List<SourceSpan>();
        var segmentStart = 0;

        foreach (Match separator in ParagraphSeparator().Matches(text))
        {
            SpanTrimming.AddTrimmed(text, segmentStart, separator.Index, spans);
            segmentStart = separator.Index + separator.Length;
        }

        SpanTrimming.AddTrimmed(text, segmentStart, text.Length, spans);
        return spans;
    }
}
