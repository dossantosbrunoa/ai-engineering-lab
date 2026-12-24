using AiEngineeringLab.Api.Features.Chunking.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.Chunking.Domain;

public sealed class ChunkingMetricsTests
{
    // The metrics use only the positions and the mid-word flag.
    private static Chunk Piece(int start, int end, bool endsMidWord = false) =>
        new(0, start, end, end - start, 0, endsMidWord, "");

    [Fact]
    public void For_CountsRepeatedAndUncoveredText()
    {
        // The second chunk is inside the first one, the third overlaps it by 2, and the last 3 units are in no chunk.
        var metrics = ChunkingMetrics.For(15, [Piece(0, 10, endsMidWord: true), Piece(2, 5), Piece(8, 12)]);

        Assert.Equal(
            new ChunkingMetrics(
                TextLength: 15,
                ChunkCount: 3,
                TotalChunkLength: 17,
                CoveredLength: 12,
                UncoveredLength: 3,
                RepeatedLength: 5,
                RedundancyRatio: 5d / 12,
                MinChunkLength: 3,
                MaxChunkLength: 10,
                AverageChunkLength: 17d / 3,
                MidWordCuts: 1),
            metrics);
    }

    [Fact]
    public void For_TextInThreeChunksIsRepeatedTwice()
    {
        var metrics = ChunkingMetrics.For(6, [Piece(0, 4), Piece(1, 5), Piece(2, 6)]);

        Assert.Equal((6, 6, 1.0), (metrics.CoveredLength, metrics.RepeatedLength, metrics.RedundancyRatio));
    }

    [Fact]
    public void For_WithoutChunks_IsZeroInsteadOfADivisionByZero() =>
        Assert.Equal(new ChunkingMetrics(5, 0, 0, 0, 5, 0, 0, 0, 0, 0, 0), ChunkingMetrics.For(5, []));
}
