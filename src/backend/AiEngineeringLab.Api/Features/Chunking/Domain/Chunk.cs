namespace AiEngineeringLab.Api.Features.Chunking.Domain;

/// <summary>One piece of the source text: <c>Content == text[Start..End)</c>.</summary>
public sealed record Chunk(
    int Index,
    int Start,
    int End,
    int Length,
    int OverlapWithPrevious,
    bool EndsMidWord,
    string Content)
{
    /// <summary>The chunks of a text, one for each span and in the same order.</summary>
    public static IReadOnlyList<Chunk> FromSpans(string text, IReadOnlyList<SourceSpan> spans)
    {
        var chunks = new List<Chunk>(spans.Count);

        for (var i = 0; i < spans.Count; i++)
        {
            var span = spans[i];
            var overlapWithPrevious = i == 0 ? 0 : Math.Max(0, spans[i - 1].End - span.Start);
            var isLast = i == spans.Count - 1;
            var endsMidWord = !isLast
                && span.End < text.Length
                && char.IsLetterOrDigit(text[span.End - 1])
                && char.IsLetterOrDigit(text[span.End]);

            chunks.Add(new Chunk(
                Index: i,
                Start: span.Start,
                End: span.End,
                Length: span.Length,
                OverlapWithPrevious: overlapWithPrevious,
                EndsMidWord: endsMidWord,
                Content: text[span.Start..span.End]));
        }

        return chunks;
    }
}
