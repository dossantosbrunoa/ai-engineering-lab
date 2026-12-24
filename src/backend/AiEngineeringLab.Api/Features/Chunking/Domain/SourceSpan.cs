namespace AiEngineeringLab.Api.Features.Chunking.Domain;

/// <summary>A half-open range [Start, End) of positions in the source text.</summary>
public readonly record struct SourceSpan(int Start, int End)
{
    public int Length => End - Start;

    /// <summary>
    /// This span without the whitespace at its start and end. Its length is 0 when nothing else is left.
    /// </summary>
    public SourceSpan Trim(string text)
    {
        var (start, end) = this;
        while (start < end && char.IsWhiteSpace(text[start])) start++;
        while (end > start && char.IsWhiteSpace(text[end - 1])) end--;

        return new SourceSpan(start, end);
    }
}
