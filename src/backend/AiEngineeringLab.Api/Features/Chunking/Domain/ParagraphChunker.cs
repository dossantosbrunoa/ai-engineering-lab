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
            spans.Add(new SourceSpan(segmentStart, separator.Index));
            segmentStart = separator.Index + separator.Length;
        }

        spans.Add(new SourceSpan(segmentStart, text.Length));
        return [.. spans.Select(span => span.Trim(text)).Where(span => span.Length > 0)];
    }
}
