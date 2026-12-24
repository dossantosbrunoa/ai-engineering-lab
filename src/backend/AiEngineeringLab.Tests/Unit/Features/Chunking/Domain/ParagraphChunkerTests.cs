using AiEngineeringLab.Api.Features.Chunking.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.Chunking.Domain;

public sealed class ParagraphChunkerTests
{
    private static string[] Paragraphs(string text) =>
        ParagraphChunker.Split(text).Select(span => text[span.Start..span.End]).ToArray();

    [Fact]
    public void SplitsAtBlankLines() => Assert.Equal(["One.", "Two."], Paragraphs("One.\n\nTwo."));

    [Fact]
    public void SplitsAtWindowsBlankLines() => Assert.Equal(["One.", "Two."], Paragraphs("One.\r\n\r\nTwo."));

    [Fact]
    public void BlankLineWithSpacesAndTabs_IsASeparator() => Assert.Equal(["One.", "Two."], Paragraphs("One.\n  \t \nTwo."));

    [Fact]
    public void SeveralBlankLines_AreOneSeparator() => Assert.Equal(["One.", "Two."], Paragraphs("One.\n\n\n\nTwo."));

    [Fact]
    public void SingleLineBreak_DoesNotSplit() => Assert.Equal(["Line one\nline two"], Paragraphs("Line one\nline two"));

    [Fact]
    public void LeadingAndTrailingBlankLines_AreIgnored() => Assert.Equal(["Body"], Paragraphs("\n\n  Body  \n\n\n"));

    [Fact]
    public void OffsetsPointToTrimmedTextInTheSource()
    {
        const string text = "  A  \n\n  B";

        var spans = ParagraphChunker.Split(text);

        Assert.Equal([new SourceSpan(2, 3), new SourceSpan(9, 10)], spans);
    }

    [Fact]
    public void WhitespaceOnly_ReturnsNoChunks() => Assert.Empty(ParagraphChunker.Split(" \n\n \t "));
}
