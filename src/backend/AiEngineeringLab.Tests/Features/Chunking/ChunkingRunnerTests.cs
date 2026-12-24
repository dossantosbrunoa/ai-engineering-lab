using System.Text.Json;
using AiEngineeringLab.Api.Features.Chunking.Application;
using AiEngineeringLab.Api.Features.Chunking.Domain;
using AiEngineeringLab.Api.Features.Chunking.Endpoints;
using ChunkingError = AiEngineeringLab.Api.Http.LabError;

namespace AiEngineeringLab.Tests.Features.Chunking;

public sealed class ChunkingRunnerTests
{
    private static ChunkingRequest Fixed(string text, int? size = 80, int? overlap = 0) =>
        new(text, ChunkingStrategies.Fixed, size, overlap);

    private static ChunkingError SingleError(ChunkingRequest request)
    {
        var outcome = ChunkingRunner.Run(request);
        Assert.False(outcome.IsValid);
        return Assert.Single(outcome.Errors);
    }

    private static ChunkingResponse Success(ChunkingRequest request)
    {
        var outcome = ChunkingRunner.Run(request);
        Assert.True(outcome.IsValid, string.Join(", ", outcome.Errors.Select(error => error.Code)));
        return outcome.Response!;
    }

    // ---- Validation ----

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n\t ")]
    public void MissingOrWhitespaceText_IsRejected(string? text)
    {
        var error = SingleError(Fixed(text!));

        Assert.Equal(ChunkingErrorCodes.TextRequired, error.Code);
        Assert.Equal("text", error.Field);
    }

    [Fact]
    public void TextAtMaximumLength_IsAccepted() =>
        Success(Fixed(new string('a', ChunkingValidator.MaxTextLength), size: 5000));

    [Fact]
    public void TextOverMaximumLength_IsRejectedWithParameters()
    {
        var error = SingleError(Fixed(new string('a', ChunkingValidator.MaxTextLength + 1), size: 5000));

        Assert.Equal(ChunkingErrorCodes.TextTooLong, error.Code);
        Assert.Equal(ChunkingValidator.MaxTextLength, error.Parameters!["max"]);
        Assert.Equal(ChunkingValidator.MaxTextLength + 1, error.Parameters!["actual"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingStrategy_IsRejected(string? strategy)
    {
        var error = SingleError(new ChunkingRequest("text", strategy, 80, 0));

        Assert.Equal(ChunkingErrorCodes.StrategyRequired, error.Code);
    }

    [Theory]
    [InlineData("semantic")]
    [InlineData("Fixed")] // identifiers are case-sensitive
    public void UnsupportedStrategy_IsRejectedWithSupportedList(string strategy)
    {
        var error = SingleError(new ChunkingRequest("text", strategy, 80, 0));

        Assert.Equal(ChunkingErrorCodes.StrategyUnsupported, error.Code);
        Assert.Equal(strategy, error.Parameters!["actual"]);
        Assert.Equal(ChunkingStrategies.All, error.Parameters!["supported"]);
    }

    [Fact]
    public void FixedWithoutChunkSize_IsRejected() =>
        Assert.Equal(ChunkingErrorCodes.ChunkSizeRequired, SingleError(Fixed("text", size: null)).Code);

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    [InlineData(5000, true)]
    [InlineData(5001, false)]
    [InlineData(-1, false)]
    public void ChunkSizeBoundaries(int size, bool valid)
    {
        var outcome = ChunkingRunner.Run(Fixed("some text", size));

        Assert.Equal(valid, outcome.IsValid);
        if (!valid)
        {
            var error = Assert.Single(outcome.Errors);
            Assert.Equal(ChunkingErrorCodes.ChunkSizeOutOfRange, error.Code);
            Assert.Equal(10, error.Parameters!["min"]);
            Assert.Equal(5000, error.Parameters!["max"]);
            Assert.Equal(size, error.Parameters!["actual"]);
        }
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(79, true)]
    [InlineData(80, false)]
    public void OverlapBoundaries(int overlap, bool valid)
    {
        var outcome = ChunkingRunner.Run(Fixed("some text", 80, overlap));

        Assert.Equal(valid, outcome.IsValid);
        if (!valid)
        {
            var error = Assert.Single(outcome.Errors);
            Assert.Equal(ChunkingErrorCodes.OverlapOutOfRange, error.Code);
            Assert.Equal(0, error.Parameters!["min"]);
            Assert.Equal(79, error.Parameters!["max"]);
            Assert.Equal(overlap, error.Parameters!["actual"]);
        }
    }

    [Fact]
    public void MissingOverlap_DefaultsToZero() =>
        Assert.Equal(0, Success(Fixed("some text", 80, overlap: null)).Configuration.Overlap);

    [Fact]
    public void OverlapIsNotCheckedWhenChunkSizeIsInvalid() =>
        Assert.Equal(ChunkingErrorCodes.ChunkSizeOutOfRange, SingleError(Fixed("text", 5, 99)).Code);

    [Fact]
    public void IndependentErrors_AreReturnedTogether()
    {
        var outcome = ChunkingRunner.Run(new ChunkingRequest("", null, null, null));

        Assert.Equal(
            [ChunkingErrorCodes.TextRequired, ChunkingErrorCodes.StrategyRequired],
            outcome.Errors.Select(error => error.Code));

        var fixedOutcome = ChunkingRunner.Run(Fixed(" ", size: 3));
        Assert.Equal(
            [ChunkingErrorCodes.TextRequired, ChunkingErrorCodes.ChunkSizeOutOfRange],
            fixedOutcome.Errors.Select(error => error.Code));
    }

    [Fact]
    public void FixedRunThatWouldProduceTooManyChunks_IsRejectedBeforeProcessing()
    {
        var error = SingleError(Fixed(new string('a', 20_000), size: 10, overlap: 9));

        Assert.Equal(ChunkingErrorCodes.TooManyChunks, error.Code);
        Assert.Equal(ChunkingValidator.MaxChunks, error.Parameters!["max"]);
        Assert.Equal(19_991, error.Parameters!["estimated"]); // ceil((20000 - 9) / 1)
    }

    [Fact]
    public void SentenceRunWithTooManyChunks_IsRejected()
    {
        var text = string.Concat(Enumerable.Repeat("a. ", 10_001));

        var error = SingleError(new ChunkingRequest(text, ChunkingStrategies.Sentence, null, null));

        Assert.Equal(ChunkingErrorCodes.TooManyChunks, error.Code);
        Assert.Equal(10_001, error.Parameters!["estimated"]);
    }

    [Fact]
    public void ParagraphRunWithTooManyChunks_IsRejected()
    {
        var text = string.Concat(Enumerable.Repeat("a\n\n", 10_001));

        var error = SingleError(new ChunkingRequest(text, ChunkingStrategies.Paragraph, null, null));

        Assert.Equal(ChunkingErrorCodes.TooManyChunks, error.Code);
        Assert.Equal(10_001, error.Parameters!["estimated"]); // exact count, checked after splitting
    }

    // ---- The bundled sample (datasets/chunking/sample.txt) ----

    private static string ReadSample()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "datasets", "chunking", "sample.txt")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return File.ReadAllText(Path.Combine(directory.FullName, "datasets", "chunking", "sample.txt"));
    }

    // Values quoted in the spec ("Redundancy vs text volume increase"). The sample has 3 paragraphs of
    // 2 sentences each. Paragraphs drop the 2 blank lines (2 units each) and the final line break: −5.
    // Sentences also drop the space between the 2 sentences of each paragraph: −5 − 3 = −8.
    [Theory]
    [InlineData(ChunkingStrategies.Paragraph, 3, 349)]
    [InlineData(ChunkingStrategies.Sentence, 6, 346)]
    public void Sample_ParagraphAndSentence_DropOnlyWhitespaceAndNeverCutInsideWords(string strategy, int chunkCount, int totalChunkLength)
    {
        var sample = ReadSample();

        var response = Success(new ChunkingRequest(sample, strategy, null, null));

        Assert.Equal(354, response.Metrics.TextLength);
        Assert.Equal(chunkCount, response.Metrics.ChunkCount);
        Assert.Equal(totalChunkLength, response.Metrics.TotalChunkLength);
        Assert.Equal(0, response.Metrics.RepeatedLength);
        Assert.Equal(0, response.Metrics.MidWordCuts);
        Assert.All(response.Chunks, chunk => Assert.False(chunk.EndsMidWord));
    }

    [Fact]
    public void CutBeforeACombiningAccent_IsNotCountedAsMidWord_KnownLimitation()
    {
        // "e" + U+0301 (combining acute accent) is one visible letter "é" made of two code units.
        // A cut between them is inside the word, but U+0301 is not a letter on its own, so it is not counted.
        var text = new string('a', 9) + "ébbbb";

        var response = Success(Fixed(text, size: 10, overlap: 0));

        Assert.Equal("aaaaaaaaae", response.Chunks[0].Content);
        Assert.False(response.Chunks[0].EndsMidWord);
        Assert.Equal(0, response.Metrics.MidWordCuts);
    }

    [Fact]
    public void ChunkSizeAndOverlap_AreIgnoredForParagraphAndSentence()
    {
        foreach (var strategy in new[] { ChunkingStrategies.Paragraph, ChunkingStrategies.Sentence })
        {
            var response = Success(new ChunkingRequest("A. B.", strategy, ChunkSize: -5, Overlap: 999));

            Assert.Equal(new ChunkingConfiguration(null, null), response.Configuration);
        }
    }

    // ---- Results ----

    [Fact]
    public void WorkedExample_ReturnsExpectedChunksAndMetrics()
    {
        var response = Success(Fixed("The cat sat on the mat.", 10, 3));

        Assert.Equal("fixed", response.Strategy);
        Assert.Equal(new ChunkingConfiguration(10, 3), response.Configuration);
        Assert.Equal("utf16-code-unit", response.CountingUnit);

        Assert.Equal(
            [
                new Chunk(0, 0, 10, 10, 0, true, "The cat sa"),
                new Chunk(1, 7, 17, 10, 3, true, " sat on th"),
                new Chunk(2, 14, 23, 9, 3, false, " the mat."),
            ],
            response.Chunks);

        var metrics = response.Metrics;
        Assert.Equal(23, metrics.TextLength);
        Assert.Equal(3, metrics.ChunkCount);
        Assert.Equal(29, metrics.TotalChunkLength);
        Assert.Equal(23, metrics.CoveredLength);
        Assert.Equal(0, metrics.UncoveredLength);
        Assert.Equal(6, metrics.RepeatedLength);
        Assert.Equal(6d / 23, metrics.RedundancyRatio, precision: 10);
        Assert.Equal(9, metrics.MinChunkLength);
        Assert.Equal(10, metrics.MaxChunkLength);
        Assert.Equal(29d / 3, metrics.AverageChunkLength, precision: 10);
        Assert.Equal(2, metrics.MidWordCuts);
    }

    [Fact]
    public void ParagraphMetrics_CountWhitespaceBetweenChunksAsUncovered()
    {
        var response = Success(new ChunkingRequest("One.\n\nTwo.", ChunkingStrategies.Paragraph, null, null));

        Assert.Equal(10, response.Metrics.TextLength);
        Assert.Equal(8, response.Metrics.CoveredLength);
        Assert.Equal(2, response.Metrics.UncoveredLength);
        Assert.Equal(0, response.Metrics.RepeatedLength);
        Assert.Equal(0, response.Metrics.RedundancyRatio);
        Assert.All(response.Chunks, chunk => Assert.Equal(0, chunk.OverlapWithPrevious));
    }

    public static TheoryData<string, int?, int?> AllStrategies => new()
    {
        { ChunkingStrategies.Fixed, 10, 0 },
        { ChunkingStrategies.Fixed, 17, 5 },
        { ChunkingStrategies.Fixed, 10, 9 },
        { ChunkingStrategies.Paragraph, null, null },
        { ChunkingStrategies.Sentence, null, null },
    };

    private const string MixedText =
        "  Olá, mundo! This is a test.\r\n\r\nEmoji 🙂 and é here... Done?\n \nLast paragraph without end";

    [Theory]
    [MemberData(nameof(AllStrategies))]
    public void ChunksAreExactOrderedSpansOfTheSource(string strategy, int? size, int? overlap)
    {
        var response = Success(new ChunkingRequest(MixedText, strategy, size, overlap));

        for (var i = 0; i < response.Chunks.Count; i++)
        {
            var chunk = response.Chunks[i];
            Assert.Equal(i, chunk.Index);
            Assert.Equal(MixedText[chunk.Start..chunk.End], chunk.Content);
            Assert.Equal(chunk.End - chunk.Start, chunk.Length);
            Assert.True(chunk.Length > 0);
            if (i > 0) Assert.True(chunk.Start > response.Chunks[i - 1].Start);
        }

        var metrics = response.Metrics;
        Assert.Equal(response.Chunks.Count, metrics.ChunkCount);
        Assert.Equal(response.Chunks.Sum(chunk => chunk.Length), metrics.TotalChunkLength);
        Assert.Equal(metrics.TotalChunkLength - metrics.CoveredLength, metrics.RepeatedLength);
        Assert.Equal(MixedText.Length - metrics.CoveredLength, metrics.UncoveredLength);
        Assert.Equal(response.Chunks.Count(chunk => chunk.EndsMidWord), metrics.MidWordCuts);
        Assert.False(response.Chunks[^1].EndsMidWord);
    }

    [Theory]
    [MemberData(nameof(AllStrategies))]
    public void SameRequest_ProducesIdenticalJson(string strategy, int? size, int? overlap)
    {
        var request = new ChunkingRequest(MixedText, strategy, size, overlap);

        var first = JsonSerializer.Serialize(ChunkingRunner.Run(request).Response);
        var second = JsonSerializer.Serialize(ChunkingRunner.Run(request).Response);

        Assert.Equal(first, second);
    }

    [Fact]
    public void FixedStrategy_CoversWholeTextIncludingWhitespace()
    {
        var response = Success(Fixed(MixedText, 10, 0));

        Assert.Equal(MixedText, string.Concat(response.Chunks.Select(chunk => chunk.Content)));
        Assert.Equal(0, response.Metrics.UncoveredLength);
    }
}
