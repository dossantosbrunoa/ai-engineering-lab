using AiEngineeringLab.Api.Features.Chunking.Domain;

namespace AiEngineeringLab.Api.Features.Chunking.Endpoints;

// HTTP JSON contracts for POST /api/labs/chunking/run. Property names are serialized in camelCase.
// All lengths and offsets are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record ChunkingRequest(string? Text, string? Strategy, int? ChunkSize, int? Overlap);

/// <summary>Only the parameters that were applied; null when the strategy does not use them.</summary>
public sealed record ChunkingConfiguration(int? ChunkSize, int? Overlap);

public sealed record ChunkingResponse(
    string Strategy,
    ChunkingConfiguration Configuration,
    string CountingUnit,
    IReadOnlyList<Chunk> Chunks,
    ChunkingMetrics Metrics);
