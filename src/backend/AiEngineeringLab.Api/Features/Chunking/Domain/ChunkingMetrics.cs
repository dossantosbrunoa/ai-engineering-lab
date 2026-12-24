namespace AiEngineeringLab.Api.Features.Chunking.Domain;

/// <summary>The summary metrics of one run. Lengths are in UTF-16 code units.</summary>
public sealed record ChunkingMetrics(
    int TextLength,
    int ChunkCount,
    int TotalChunkLength,
    int CoveredLength,
    int UncoveredLength,
    int RepeatedLength,
    double RedundancyRatio,
    int MinChunkLength,
    int MaxChunkLength,
    double AverageChunkLength,
    int MidWordCuts)
{
    /// <summary>The metrics of the chunks of a text with <paramref name="textLength"/> code units.</summary>
    public static ChunkingMetrics For(int textLength, IReadOnlyList<Chunk> chunks)
    {
        var total = 0;
        var covered = 0;
        var coveredUntil = 0; // Chunks are ordered by start, so a sweep finds the union of all spans.

        foreach (var chunk in chunks)
        {
            total += chunk.Length;
            covered += Math.Max(0, chunk.End - Math.Max(chunk.Start, coveredUntil));
            coveredUntil = Math.Max(coveredUntil, chunk.End);
        }

        var repeated = total - covered;

        return new ChunkingMetrics(
            TextLength: textLength,
            ChunkCount: chunks.Count,
            TotalChunkLength: total,
            CoveredLength: covered,
            UncoveredLength: textLength - covered,
            RepeatedLength: repeated,
            RedundancyRatio: covered == 0 ? 0 : (double)repeated / covered,
            MinChunkLength: chunks.Count == 0 ? 0 : chunks.Min(chunk => chunk.Length),
            MaxChunkLength: chunks.Count == 0 ? 0 : chunks.Max(chunk => chunk.Length),
            AverageChunkLength: chunks.Count == 0 ? 0 : (double)total / chunks.Count,
            MidWordCuts: chunks.Count(chunk => chunk.EndsMidWord));
    }
}
