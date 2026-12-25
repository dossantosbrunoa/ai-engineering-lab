namespace AiEngineeringLab.Application.HybridRetrieval;

/// <summary>What the loading and the search need from the "HybridSearch" configuration section.</summary>
public sealed class HybridRetrievalSettings
{
    public const string SectionName = "HybridSearch";

    /// <summary>The exact model tag; there is no fallback to another tag.</summary>
    public string Model { get; set; } = "embeddinggemma:300m-qat-q4_0";

    /// <summary>
    /// Passages sent to Ollama in one call by the background loading; each batch is committed on its own. The value of
    /// LAB-004 since ADR-009. On the development computer (2026-12-09), batches of 32 of this corpus took 10 to 48 s.
    /// </summary>
    public int SeedBatchSize { get; set; } = 32;

    /// <summary>The time limit of one Ollama call of the background loading; no HTTP request waits for it.</summary>
    public TimeSpan SeedTimeout { get; set; } = TimeSpan.FromMinutes(10);
}
