namespace AiEngineeringLab.Api.Features.Chunking.Domain;

/// <summary>
/// Cuts the text every <c>chunkSize</c> UTF-16 code units. Each new chunk starts <c>overlap</c>
/// units before the previous one ended, so those units appear in both chunks.
/// Whitespace is kept exactly as it is; chunks are never trimmed.
/// </summary>
public static class FixedSizeChunker
{
    public static IReadOnlyList<SourceSpan> Split(string text, int chunkSize, int overlap)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfLessThan(chunkSize, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(overlap);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(overlap, chunkSize);

        var spans = new List<SourceSpan>();
        if (text.Length == 0) return spans;

        var start = 0;
        while (true)
        {
            var end = Math.Min(start + chunkSize, text.Length);

            // Never split a surrogate pair (for example most emoji take 2 code units).
            if (end < text.Length && char.IsHighSurrogate(text[end - 1]))
            {
                end = end - 1 > start ? end - 1 : end + 1;
            }

            spans.Add(new SourceSpan(start, end));
            if (end == text.Length) break;

            var next = end - overlap;

            // Do not start in the middle of a surrogate pair: include the whole pair instead.
            if (next > 0 && char.IsLowSurrogate(text[next]) && char.IsHighSurrogate(text[next - 1]))
            {
                next--;
            }

            // Progress guard: the surrogate adjustments above can cancel the step when
            // overlap = chunkSize - 1. Always move forward by at least one character.
            if (next <= start)
            {
                next = start + 1;
                if (next < text.Length && char.IsLowSurrogate(text[next])) next++;
            }

            start = next;
        }

        return spans;
    }
}
