using AiEngineeringLab.Api.Features.Tokenization.Application;
using AiEngineeringLab.Api.Features.Tokenization.Domain;
using AiEngineeringLab.Api.Features.Tokenization.Endpoints;

namespace AiEngineeringLab.Tests.Unit.Features.Tokenization.Application;

/// <summary>
/// The response of a run: its metrics and which tokenizer ran. The tokens themselves are checked in TextTokenizerTests.
/// </summary>
public sealed class TokenizationRunnerTests
{
    private static TokenizationResponse RunOk(string text)
    {
        var outcome = new TokenizationRunner().Run(new TokenizationRequest(text));
        Assert.True(outcome.IsValid, string.Join(", ", outcome.Errors.Select(e => e.Code)));
        return outcome.Response!;
    }

    private static string Sample(string fileName) => File.ReadAllText(RepositoryFiles.PathTo("datasets", "tokenization", fileName));

    public static TheoryData<string> SampleFiles => new() { "portuguese.txt", "english.txt", "japanese.txt", "sample.json", "csharp.txt" };

    // ---- Invariants for every sample ----

    [Theory]
    [MemberData(nameof(SampleFiles))]
    public void Sample_MatchesTheLibraryCountsAndRoundTrips(string fileName)
    {
        var text = Sample(fileName);
        var response = RunOk(text);
        var ids = response.Tokens.Select(t => t.Id).ToArray();

        // The same sequence as EncodeToIds, the same count as CountTokens, and indices 0..n-1 in order.
        Assert.Equal(TextTokenizer.Tokenizer.EncodeToIds(text), ids);
        Assert.Equal(TextTokenizer.Tokenizer.CountTokens(text), response.Metrics.TokenCount);
        Assert.Equal(Enumerable.Range(0, ids.Length), response.Tokens.Select(t => t.Index));
        Assert.Equal(text.Length, response.Metrics.TextLength);

        // Decoding the complete sequence gives back the original text exactly.
        Assert.Equal(text, TextTokenizer.Tokenizer.Decode(ids));

        // These samples have no partial characters, so every value is text and together they rebuild the input.
        Assert.All(response.Tokens, t => Assert.NotNull(t.Value));
        Assert.Equal(text, string.Concat(response.Tokens.Select(t => t.Value)));
    }

    [Fact]
    public void Response_IdentifiesTheTokenizerThatRan()
    {
        var response = RunOk("Hello");

        Assert.Equal("Tiktoken (Microsoft.ML.Tokenizers 3.0.0)", response.Tokenizer);
        Assert.Equal("o200k_base", response.Encoding);
        Assert.Equal("utf16-code-unit", response.CountingUnit);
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
        var metrics = RunOk(Sample(fileName)).Metrics;

        Assert.Equal(textLength, metrics.TextLength);
        Assert.Equal(tokenCount, metrics.TokenCount);
    }

    // Cited by the About text: the way the text is written also affects the count. Same data, only the
    // formatting changes (recorded on 2026-11-29 with this tokenizer).
    [Fact]
    public void JsonSample_WrittenOnOneLine_ProducesFewerTokensThanIndented()
    {
        var indented = RunOk(Sample("sample.json")).Metrics;
        var compact = RunOk("""{"name":"John","age":30,"country":"Brazil"}""").Metrics;

        Assert.Equal((56, 23), (indented.TextLength, indented.TokenCount));
        Assert.Equal((43, 13), (compact.TextLength, compact.TokenCount));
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
        var response = RunOk(text);

        Assert.All(response.Tokens, t => Assert.NotNull(t.Value));
        Assert.Equal(text, string.Concat(response.Tokens.Select(t => t.Value)));
        Assert.Equal(text, TextTokenizer.Tokenizer.Decode(response.Tokens.Select(t => t.Id)));
        Assert.Equal(text.Length, response.Metrics.TextLength);
    }
}
