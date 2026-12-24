using AiEngineeringLab.Api.Features.Chunking.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.Chunking.Domain;

public sealed class SourceSpanTests
{
    [Theory]
    [InlineData("  ab c \r\n", 0, 9, 2, 6)] // Only the ends are trimmed, not the space in the middle.
    [InlineData("abc", 0, 3, 0, 3)]
    [InlineData("a b c", 1, 4, 2, 3)] // Never looks outside the span.
    public void Trim_RemovesTheWhitespaceAtBothEnds(string text, int start, int end, int expectedStart, int expectedEnd) =>
        Assert.Equal(new SourceSpan(expectedStart, expectedEnd), new SourceSpan(start, end).Trim(text));

    [Theory]
    [InlineData(" \t\n ", 0, 4)]
    [InlineData("abc", 1, 1)]
    public void Trim_LeavesALengthOfZeroWhenNothingElseIsThere(string text, int start, int end) =>
        Assert.Equal(0, new SourceSpan(start, end).Trim(text).Length);
}
