using AiEngineeringLab.Domain.Chunking;

namespace AiEngineeringLab.Application.UseCases.Chunking;

/// <summary>The chunks of one run. <c>ChunkSize</c> and <c>Overlap</c> are null when the strategy does not use them.</summary>
public sealed record ChunkingResult(
    string Strategy, int? ChunkSize, int? Overlap, IReadOnlyList<Chunk> Chunks, ChunkingMetrics Metrics);
