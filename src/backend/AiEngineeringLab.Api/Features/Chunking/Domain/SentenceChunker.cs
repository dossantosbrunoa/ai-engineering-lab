namespace AiEngineeringLab.Api.Features.Chunking.Domain;

/// <summary>
/// Cuts the text after sentence-ending punctuation (. ! ? …), including any closing quotes or
/// brackets right after it, when it is followed by whitespace or the end of the text.
/// A blank line (paragraph break) also ends a sentence. Each sentence is trimmed.
/// This is a simple rule, not linguistic analysis: "Dr. Silva" is split, "3.14" is not.
/// </summary>
public static class SentenceChunker
{
    private const string Terminators = ".!?…";
    private const string Closers = "\"”'’)]";

    public static IReadOnlyList<SourceSpan> Split(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var spans = new List<SourceSpan>();

        foreach (var paragraph in ParagraphChunker.Split(text))
        {
            var sentenceStart = paragraph.Start;

            for (var i = paragraph.Start; i < paragraph.End; i++)
            {
                if (!Terminators.Contains(text[i])) continue;

                var end = i + 1;
                while (end < paragraph.End && Closers.Contains(text[end])) end++;

                if (end == paragraph.End || char.IsWhiteSpace(text[end]))
                {
                    spans.Add(new SourceSpan(sentenceStart, end));
                    sentenceStart = end;
                    i = end - 1;
                }
            }

            spans.Add(new SourceSpan(sentenceStart, paragraph.End));
        }

        return [.. spans.Select(span => span.Trim(text)).Where(span => span.Length > 0)];
    }
}
