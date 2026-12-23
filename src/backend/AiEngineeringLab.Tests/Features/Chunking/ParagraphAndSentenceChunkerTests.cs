using AiEngineeringLab.Api.Features.Chunking.Domain;

namespace AiEngineeringLab.Tests.Features.Chunking;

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

public sealed class SentenceChunkerTests
{
    private static string[] Sentences(string text) =>
        SentenceChunker.Split(text).Select(span => text[span.Start..span.End]).ToArray();

    [Fact]
    public void SplitsAfterTerminators() =>
        Assert.Equal(["One.", "Two!", "Three?", "Four…", "Five"], Sentences("One. Two! Three? Four… Five"));

    [Fact]
    public void ClosingQuotesAndBracketsStayWithTheSentence() =>
        Assert.Equal(["He said \"hi.\"", "(Really.)", "Next"], Sentences("He said \"hi.\" (Really.) Next"));

    [Fact]
    public void Ellipsis_MadeOfDots_SplitsOnlyAfterTheLastDot() =>
        Assert.Equal(["Wait...", "Go"], Sentences("Wait... Go"));

    [Fact]
    public void DecimalNumber_IsNotSplit() => Assert.Equal(["Pi is 3.14 today."], Sentences("Pi is 3.14 today."));

    [Fact]
    public void Abbreviation_IsSplit_KnownLimitation() =>
        Assert.Equal(["Dr.", "Silva arrived."], Sentences("Dr. Silva arrived."));

    [Fact]
    public void NoPunctuation_IsOneSentence() => Assert.Equal(["no punctuation here"], Sentences("no punctuation here"));

    [Fact]
    public void ParagraphBreak_EndsASentence() => Assert.Equal(["Title", "Body text."], Sentences("Title\n\nBody text."));

    [Fact]
    public void SingleLineBreakAfterTerminator_Splits() => Assert.Equal(["One.", "Two."], Sentences("One.\nTwo."));

    [Fact]
    public void WindowsLineBreakAfterTerminator_Splits() => Assert.Equal(["One.", "Two."], Sentences("One.\r\nTwo."));

    [Fact]
    public void WindowsBlankLine_EndsASentence() => Assert.Equal(["Title", "Body text."], Sentences("Title\r\n\r\nBody text."));

    [Fact]
    public void PortugueseText_IsSplitBySameRules() =>
        Assert.Equal(["Olá, mundo!", "Tudo bem?", "Sim."], Sentences("Olá, mundo! Tudo bem? Sim."));
}
