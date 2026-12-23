namespace AiEngineeringLab.Api.Features.Chunking.Domain;

/// <summary>Turns spans into chunks and computes the summary metrics shown in the lab.</summary>
public static class ChunkMetrics
{
    public static IReadOnlyList<Chunk> BuildChunks(string text, IReadOnlyList<SourceSpan> spans)
    {
        var chunks = new List<Chunk>(spans.Count);

        for (var i = 0; i < spans.Count; i++)
        {
            var span = spans[i];
            var overlapWithPrevious = i == 0 ? 0 : Math.Max(0, spans[i - 1].End - span.Start);
            var isLast = i == spans.Count - 1;
            var endsMidWord = !isLast
                && span.End < text.Length
                && char.IsLetterOrDigit(text[span.End - 1])
                && char.IsLetterOrDigit(text[span.End]);

            chunks.Add(new Chunk(
                Index: i,
                Start: span.Start,
                End: span.End,
                Length: span.Length,
                OverlapWithPrevious: overlapWithPrevious,
                EndsMidWord: endsMidWord,
                Content: text[span.Start..span.End]));
        }

        return chunks;
    }

    public static ChunkingMetrics Calculate(int textLength, IReadOnlyList<Chunk> chunks)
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
