using AiEngineeringLab.Api.Features.Chunking.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.Chunking.Domain;

public sealed class FixedSizeChunkerTests
{
    private static string[] Contents(string text, int size, int overlap) =>
        FixedSizeChunker.Split(text, size, overlap).Select(span => text[span.Start..span.End]).ToArray();

    // Hand-checked worked examples documented in docs/labs/LAB-001-chunking.md (Algorithms → fixed).
    [Fact]
    public void WorkedExample_English_ProducesDocumentedChunks()
    {
        const string text = "The cat sat on the mat.";

        Assert.Equal(23, text.Length);
        Assert.Equal(["The cat sa", "t on the m", "at."], Contents(text, 10, 0));
        Assert.Equal(["The cat sa", " sat on th", " the mat."], Contents(text, 10, 3));
    }

    [Fact]
    public void WorkedExample_Portuguese_ProducesDocumentedChunks()
    {
        const string text = "O gato subiu no telhado.";

        Assert.Equal(24, text.Length);
        Assert.Equal(["O gato sub", "iu no telh", "ado."], Contents(text, 10, 0));
        Assert.Equal(["O gato sub", "subiu no t", "o telhado."], Contents(text, 10, 3));
    }

    [Fact]
    public void EmptyText_ReturnsNoChunks() => Assert.Empty(FixedSizeChunker.Split("", 10, 0));

    [Fact]
    public void TextShorterThanSize_ReturnsOneChunk()
    {
        var spans = FixedSizeChunker.Split("short", 10, 3);

        Assert.Equal([new SourceSpan(0, 5)], spans);
    }

    [Fact]
    public void TextExactlyChunkSize_ReturnsOneChunk()
    {
        var spans = FixedSizeChunker.Split(new string('a', 10), 10, 0);

        Assert.Equal([new SourceSpan(0, 10)], spans);
    }

    [Fact]
    public void TextTwiceChunkSize_ReturnsTwoChunks()
    {
        var spans = FixedSizeChunker.Split(new string('a', 20), 10, 0);

        Assert.Equal([new SourceSpan(0, 10), new SourceSpan(10, 20)], spans);
    }

    [Fact]
    public void Overlap_StartsEachChunkOverlapUnitsBeforePreviousEnd()
    {
        var spans = FixedSizeChunker.Split(new string('a', 25), 10, 4);

        Assert.Equal([new SourceSpan(0, 10), new SourceSpan(6, 16), new SourceSpan(12, 22), new SourceSpan(18, 25)], spans);
    }

    [Fact]
    public void MaximumOverlap_AdvancesOneCharacterAtATime()
    {
        var spans = FixedSizeChunker.Split(new string('a', 13), 10, 9);

        Assert.Equal([0, 1, 2, 3], spans.Select(span => span.Start));
        Assert.All(spans, span => Assert.Equal(10, span.Length));
    }

    [Fact]
    public void Whitespace_IsPreservedExactly()
    {
        const string text = "  a  \n\n b \t";

        var contents = Contents(text, 10, 0);

        Assert.Equal(["  a  \n\n b ", "\t"], contents);
    }

    [Fact]
    public void Emoji_AtBoundary_IsNotSplit()
    {
        // "🙂" is 2 UTF-16 code units. A boundary at 10 would fall between them.
        var text = new string('a', 9) + "🙂" + "bbbb"; // 15 code units

        var spans = FixedSizeChunker.Split(text, 10, 0);

        // The first chunk is one unit shorter (9) so the emoji stays whole in the second chunk.
        Assert.Equal([new SourceSpan(0, 9), new SourceSpan(9, 15)], spans);
        Assert.Equal("🙂bbbb", text[spans[1].Start..spans[1].End]);
    }

    [Fact]
    public void Emoji_AtOverlapStart_IsIncludedWhole()
    {
        // Chunk 1 is [0,10). With overlap 3 the next start (7) would be the second half of the emoji at 6..8.
        var text = "aaaaaa🙂bbbbbbbbbb";

        var spans = FixedSizeChunker.Split(text, 10, 3);

        Assert.Equal(6, spans[1].Start);
        Assert.All(spans, span =>
        {
            Assert.False(char.IsLowSurrogate(text[span.Start]));
            Assert.False(span.End < text.Length && char.IsHighSurrogate(text[span.End - 1]));
        });
    }

    [Fact]
    public void MaximumOverlap_WithEmoji_StillTerminatesAndNeverSplitsPairs()
    {
        var text = string.Concat(Enumerable.Repeat("ab🙂", 20));

        var spans = FixedSizeChunker.Split(text, 10, 9);

        Assert.Equal(text.Length, spans[^1].End);
        Assert.True(spans.Zip(spans.Skip(1)).All(pair => pair.Second.Start > pair.First.Start));
        Assert.All(spans, span => Assert.False(char.IsLowSurrogate(text[span.Start])));
    }

    [Fact]
    public void AccentedLetter_CountsAsOneUnit()
    {
        var spans = FixedSizeChunker.Split("éééééééééééé", 10, 0); // 12 precomposed "é"

        Assert.Equal([10, 2], spans.Select(span => span.Length));
    }

    [Fact]
    public void CombiningAccent_CanBeSeparatedFromItsLetter_KnownLimitation()
    {
        // "e" + U+0301 (combining acute accent) looks like one "é" but is 2 code units.
        var text = new string('a', 9) + "é" + "b";

        var contents = Contents(text, 10, 0);

        Assert.EndsWith("e", contents[0]);
        Assert.StartsWith("́", contents[1]);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, -1)]
    [InlineData(10, 10)]
    public void InvalidArguments_Throw(int size, int overlap) =>
        Assert.ThrowsAny<ArgumentException>(() => FixedSizeChunker.Split("text", size, overlap));
}
