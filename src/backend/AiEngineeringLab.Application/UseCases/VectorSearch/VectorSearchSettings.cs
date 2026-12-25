namespace AiEngineeringLab.Application.UseCases.VectorSearch;

/// <summary>What the lab's operations need from the "VectorSearch" configuration section.</summary>
public sealed class VectorSearchSettings
{
    public const string SectionName = "VectorSearch";

    /// <summary>The exact model tag; there is no fallback to another tag.</summary>
    public string Model { get; set; } = "embeddinggemma:300m-qat-q4_0";

    /// <summary>
    /// Passages sent to Ollama in one call by the background loading (<c>SeedJob</c>); each batch is committed
    /// on its own, so a cancelled loading keeps every finished batch and loses at most this many embeddings. On the
    /// development computer (CPU only, Compose, 2026-12-06), calls alternating between sizes took 1.9 to 5.4 s per
    /// passage with 2 passages, 2.2 s with 32 and 2.4 to 2.6 s with 64: a larger batch was not faster per passage, so
    /// 32 keeps a batch near a minute, with frequent progress.
    /// </summary>
    public int SeedBatchSize { get; set; } = 32;

    /// <summary>
    /// The time limit of one Ollama call of the background loading. No HTTP request waits for it, so it can be far
    /// above the limit of the other calls: a batch of 32 took about 70 seconds, and one of 64 up to 4.5 minutes, on the
    /// development computer.
    /// </summary>
    public TimeSpan SeedTimeout { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// The time limit of one CREATE INDEX of the background loading, in place of the connection string's Command
    /// Timeout (50 s), which still applies to searches: with the 10,000 vectors of the corpus used until 2026-12-22,
    /// building HNSW took about 27 s on the development computer, so a slower computer could pass 50 s. With the 573 of
    /// the shared corpus it was not measured; the limit is kept for larger corpora and slower computers.
    /// </summary>
    public TimeSpan IndexBuildTimeout { get; set; } = TimeSpan.FromMinutes(10);
}
