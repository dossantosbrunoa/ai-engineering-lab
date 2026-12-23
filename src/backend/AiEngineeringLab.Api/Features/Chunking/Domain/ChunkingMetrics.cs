namespace AiEngineeringLab.Api.Features.Chunking.Domain;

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
    int MidWordCuts);
