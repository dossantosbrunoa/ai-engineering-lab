using AiEngineeringLab.Api.Features.Chunking.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.Chunking.Domain;

public sealed class ChunkTests
{
    [Fact]
    public void FromSpans_BuildsOneChunkForEachSpanInTheSameOrder()
    {
        var chunks = Chunk.FromSpans("The cat sat", [new SourceSpan(0, 6), new SourceSpan(4, 11)]);

        Assert.Equal(
            [
                new Chunk(0, 0, 6, 6, 0, true, "The ca"),
                new Chunk(1, 4, 11, 7, 2, false, "cat sat"),
            ],
            chunks);
    }

    [Fact]
    public void FromSpans_WithoutSpans_HasNoChunks() => Assert.Empty(Chunk.FromSpans("text", []));

    [Fact]
    public void FromSpans_AGapBetweenSpansIsNotAnOverlap()
    {
        var chunks = Chunk.FromSpans("One.  Two.", [new SourceSpan(0, 4), new SourceSpan(6, 10)]);

        Assert.Equal(0, chunks[1].OverlapWithPrevious);
    }

    [Theory]
    [InlineData("abcd", 2, true)]
    [InlineData("1234", 2, true)]
    [InlineData("ab cd", 2, false)] // The next character is a space.
    [InlineData("ab cd", 3, false)] // The last character is a space.
    [InlineData("ab.cd", 2, false)]
    public void FromSpans_ACutIsMidWordOnlyBetweenTwoLettersOrDigits(string text, int cut, bool expected)
    {
        var chunks = Chunk.FromSpans(text, [new SourceSpan(0, cut), new SourceSpan(cut, text.Length)]);

        Assert.Equal(expected, chunks[0].EndsMidWord);
    }

    [Fact]
    public void FromSpans_TheLastChunkNeverEndsMidWord() =>
        Assert.False(Assert.Single(Chunk.FromSpans("abcd", [new SourceSpan(0, 2)])).EndsMidWord);
}
