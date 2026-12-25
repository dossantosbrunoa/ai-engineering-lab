namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>What was recorded when the loading of the stored collection started: its corpus, its size and its model.</summary>
public sealed record CollectionResult(
    string CorpusSha256, int ExpectedCount, string ModelTag, string ModelDigest, string EmbeddingProfile);
