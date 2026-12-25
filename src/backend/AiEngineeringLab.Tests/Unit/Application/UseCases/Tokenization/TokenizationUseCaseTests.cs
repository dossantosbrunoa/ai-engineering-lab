using AiEngineeringLab.Application.UseCases.Tokenization;
using AiEngineeringLab.Domain.Tokenization;

namespace AiEngineeringLab.Tests.Unit.Application.UseCases.Tokenization;

/// <summary>
/// The result of a run: its metrics and which tokenizer ran. The tokens themselves are checked in TextTokenizerTests.
/// </summary>
public sealed class TokenizationUseCaseTests
{
    private static TokenizationResult RunOk(string text)
    {
        var outcome = new TokenizationUseCase().Run(new TokenizationInput(text));
        Assert.True(outcome.Value is not null, string.Join(", ", outcome.Errors.Select(e => e.Code)));
        return outcome.Value!;
    }

    private static string Sample(string fileName) => File.ReadAllText(RepositoryFiles.PathTo("datasets", "tokenization", fileName));

    public static TheoryData<string> SampleFiles => new() { "portuguese.txt", "english.txt", "japanese.txt", "sample.json", "csharp.txt" };

    // ---- Invariants for every sample ----

    [Theory]
    [MemberData(nameof(SampleFiles))]
    public void Sample_MatchesTheLibraryCountsAndRoundTrips(string fileName)
    {
        var text = Sample(fileName);
        var result = RunOk(text);
        var ids = result.Tokens.Select(t => t.Id).ToArray();

        // The same sequence as EncodeToIds, the same count as CountTokens, and indices 0..n-1 in order.
        Assert.Equal(TextTokenizer.Tokenizer.EncodeToIds(text), ids);
        Assert.Equal(TextTokenizer.Tokenizer.CountTokens(text), result.Tokens.Count);
        Assert.Equal(Enumerable.Range(0, ids.Length), result.Tokens.Select(t => t.Index));
        Assert.Equal(text.Length, result.TextLength);

        // Decoding the complete sequence gives back the original text exactly.
        Assert.Equal(text, TextTokenizer.Tokenizer.Decode(ids));

        // These samples have no partial characters, so every value is text and together they rebuild the input.
        Assert.All(result.Tokens, t => Assert.NotNull(t.Value));
        Assert.Equal(text, string.Concat(result.Tokens.Select(t => t.Value)));
    }

    // Recorded in docs/labs/LAB-006-tokenization.md ("Static samples"). The About conclusion (p2) notes that the
    // samples differ in several factors at once, so these counts do not show which factor causes a difference.
    [Theory]
    [InlineData("portuguese.txt", 78, 14)]
    [InlineData("english.txt", 45, 9)]
    [InlineData("japanese.txt", 31, 24)]
    [InlineData("sample.json", 56, 23)]
    [InlineData("csharp.txt", 42, 8)]
    public void Samples_HaveTheRecordedLengthsAndTokenCounts(string fileName, int textLength, int tokenCount)
    {
        var result = RunOk(Sample(fileName));

        Assert.Equal(textLength, result.TextLength);
        Assert.Equal(tokenCount, result.Tokens.Count);
    }

    // Cited by the About text: the way the text is written also affects the count. Same data, only the
    // formatting changes (recorded on 2026-11-29 with this tokenizer).
    [Fact]
    public void JsonSample_WrittenOnOneLine_ProducesFewerTokensThanIndented()
    {
        var indented = RunOk(Sample("sample.json"));
        var compact = RunOk("""{"name":"John","age":30,"country":"Brazil"}""");

        Assert.Equal((56, 23), (indented.TextLength, indented.Tokens.Count));
        Assert.Equal((43, 13), (compact.TextLength, compact.Tokens.Count));
    }

    // ---- Whitespace and Unicode ----

    [Theory]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\n")]
    [InlineData("  two  spaces\r\nline")]
    [InlineData(" leading and trailing ")]
    [InlineData("café")] // é as one code point
    [InlineData("café")] // e followed by a combining accent
    [InlineData("Ünïcödé ÀÉÎÕÜ ção")]
    [InlineData("tab\there")]
    public void OrdinaryText_EveryValueIsTextAndTheValuesRebuildTheInput(string text)
    {
        var result = RunOk(text);

        Assert.All(result.Tokens, t => Assert.NotNull(t.Value));
        Assert.Equal(text, string.Concat(result.Tokens.Select(t => t.Value)));
        Assert.Equal(text, TextTokenizer.Tokenizer.Decode(result.Tokens.Select(t => t.Id)));
        Assert.Equal(text.Length, result.TextLength);
    }
}
