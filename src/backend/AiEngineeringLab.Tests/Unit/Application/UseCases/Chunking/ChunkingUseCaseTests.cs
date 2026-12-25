using System.Text.Json;
using AiEngineeringLab.Application.UseCases.Chunking;
using AiEngineeringLab.Domain.Chunking;
using ChunkingError = AiEngineeringLab.Application.Errors.LabError;

namespace AiEngineeringLab.Tests.Unit.Application.UseCases.Chunking;

public sealed class ChunkingUseCaseTests
{
    private static ChunkingInput Fixed(string text, int? size = 80, int? overlap = 0) =>
        new(text, ChunkingStrategies.Fixed, size, overlap);

    private static ChunkingError SingleError(ChunkingInput input)
    {
        var outcome = new ChunkingUseCase().Run(input);
        Assert.Null(outcome.Value);
        return Assert.Single(outcome.Errors);
    }

    private static ChunkingResult Success(ChunkingInput input)
    {
        var outcome = new ChunkingUseCase().Run(input);
        Assert.True(outcome.Value is not null, string.Join(", ", outcome.Errors.Select(error => error.Code)));
        return outcome.Value!;
    }

    // ---- The maximum number of chunks, checked after splitting ----

    [Fact]
    public void SentenceRunWithTooManyChunks_IsRejected()
    {
        var text = string.Concat(Enumerable.Repeat("a. ", 10_001));

        var error = SingleError(new ChunkingInput(text, ChunkingStrategies.Sentence, null, null));

        Assert.Equal(ChunkingErrorCodes.TooManyChunks, error.Code);
        Assert.Equal(10_001, error.Parameters!["estimated"]);
    }

    [Fact]
    public void ParagraphRunWithTooManyChunks_IsRejected()
    {
        var text = string.Concat(Enumerable.Repeat("a\n\n", 10_001));

        var error = SingleError(new ChunkingInput(text, ChunkingStrategies.Paragraph, null, null));

        Assert.Equal(ChunkingErrorCodes.TooManyChunks, error.Code);
        Assert.Equal(10_001, error.Parameters!["estimated"]); // exact count, checked after splitting
    }

    // ---- The bundled sample (datasets/chunking/sample.txt) ----

    private static string ReadSample() => File.ReadAllText(RepositoryFiles.PathTo("datasets", "chunking", "sample.txt"));

    // Values quoted in the spec ("Redundancy vs text volume increase"). The sample has 3 paragraphs of
    // 2 sentences each. Paragraphs drop the 2 blank lines (2 units each) and the final line break: −5.
    // Sentences also drop the space between the 2 sentences of each paragraph: −5 − 3 = −8.
    [Theory]
    [InlineData(ChunkingStrategies.Paragraph, 3, 349)]
    [InlineData(ChunkingStrategies.Sentence, 6, 346)]
    public void Sample_ParagraphAndSentence_DropOnlyWhitespaceAndNeverCutInsideWords(string strategy, int chunkCount, int totalChunkLength)
    {
        var sample = ReadSample();

        var result = Success(new ChunkingInput(sample, strategy, null, null));

        Assert.Equal(354, result.Metrics.TextLength);
        Assert.Equal(chunkCount, result.Metrics.ChunkCount);
        Assert.Equal(totalChunkLength, result.Metrics.TotalChunkLength);
        Assert.Equal(0, result.Metrics.RepeatedLength);
        Assert.Equal(0, result.Metrics.MidWordCuts);
        Assert.All(result.Chunks, chunk => Assert.False(chunk.EndsMidWord));
    }

    [Fact]
    public void CutBeforeACombiningAccent_IsNotCountedAsMidWord_KnownLimitation()
    {
        // "e" + U+0301 (combining acute accent) is one visible letter "é" made of two code units.
        // A cut between them is inside the word, but U+0301 is not a letter on its own, so it is not counted.
        var text = new string('a', 9) + "ébbbb";

        var result = Success(Fixed(text, size: 10, overlap: 0));

        Assert.Equal("aaaaaaaaae", result.Chunks[0].Content);
        Assert.False(result.Chunks[0].EndsMidWord);
        Assert.Equal(0, result.Metrics.MidWordCuts);
    }

    [Fact]
    public void ChunkSizeAndOverlap_AreIgnoredForParagraphAndSentence()
    {
        foreach (var strategy in new[] { ChunkingStrategies.Paragraph, ChunkingStrategies.Sentence })
        {
            var result = Success(new ChunkingInput("A. B.", strategy, ChunkSize: -5, Overlap: 999));

            Assert.Equal(((int?)null, (int?)null), (result.ChunkSize, result.Overlap));
        }
    }

    // ---- Results ----

    [Fact]
    public void MissingOverlap_DefaultsToZero() =>
        Assert.Equal(0, Success(Fixed("some text", 80, overlap: null)).Overlap);

    [Fact]
    public void WorkedExample_ReturnsExpectedChunksAndMetrics()
    {
        var result = Success(Fixed("The cat sat on the mat.", 10, 3));

        Assert.Equal("fixed", result.Strategy);
        Assert.Equal((10, 3), (result.ChunkSize, result.Overlap));

        Assert.Equal(
            [
                new Chunk(0, 0, 10, 10, 0, true, "The cat sa"),
                new Chunk(1, 7, 17, 10, 3, true, " sat on th"),
                new Chunk(2, 14, 23, 9, 3, false, " the mat."),
            ],
            result.Chunks);

        var metrics = result.Metrics;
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
        var result = Success(new ChunkingInput("One.\n\nTwo.", ChunkingStrategies.Paragraph, null, null));

        Assert.Equal(10, result.Metrics.TextLength);
        Assert.Equal(8, result.Metrics.CoveredLength);
        Assert.Equal(2, result.Metrics.UncoveredLength);
        Assert.Equal(0, result.Metrics.RepeatedLength);
        Assert.Equal(0, result.Metrics.RedundancyRatio);
        Assert.All(result.Chunks, chunk => Assert.Equal(0, chunk.OverlapWithPrevious));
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
        var result = Success(new ChunkingInput(MixedText, strategy, size, overlap));

        for (var i = 0; i < result.Chunks.Count; i++)
        {
            var chunk = result.Chunks[i];
            Assert.Equal(i, chunk.Index);
            Assert.Equal(MixedText[chunk.Start..chunk.End], chunk.Content);
            Assert.Equal(chunk.End - chunk.Start, chunk.Length);
            Assert.True(chunk.Length > 0);
            if (i > 0) Assert.True(chunk.Start > result.Chunks[i - 1].Start);
        }

        var metrics = result.Metrics;
        Assert.Equal(result.Chunks.Count, metrics.ChunkCount);
        Assert.Equal(result.Chunks.Sum(chunk => chunk.Length), metrics.TotalChunkLength);
        Assert.Equal(metrics.TotalChunkLength - metrics.CoveredLength, metrics.RepeatedLength);
        Assert.Equal(MixedText.Length - metrics.CoveredLength, metrics.UncoveredLength);
        Assert.Equal(result.Chunks.Count(chunk => chunk.EndsMidWord), metrics.MidWordCuts);
        Assert.False(result.Chunks[^1].EndsMidWord);
    }

    [Theory]
    [MemberData(nameof(AllStrategies))]
    public void SameRequest_ProducesIdenticalJson(string strategy, int? size, int? overlap)
    {
        var input = new ChunkingInput(MixedText, strategy, size, overlap);

        var first = JsonSerializer.Serialize(new ChunkingUseCase().Run(input).Value);
        var second = JsonSerializer.Serialize(new ChunkingUseCase().Run(input).Value);

        Assert.Equal(first, second);
    }

    [Fact]
    public void FixedStrategy_CoversWholeTextIncludingWhitespace()
    {
        var result = Success(Fixed(MixedText, 10, 0));

        Assert.Equal(MixedText, string.Concat(result.Chunks.Select(chunk => chunk.Content)));
        Assert.Equal(0, result.Metrics.UncoveredLength);
    }
}
