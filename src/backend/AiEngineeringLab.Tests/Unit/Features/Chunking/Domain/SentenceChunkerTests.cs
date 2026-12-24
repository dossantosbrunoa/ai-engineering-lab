using AiEngineeringLab.Api.Features.Chunking.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.Chunking.Domain;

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
