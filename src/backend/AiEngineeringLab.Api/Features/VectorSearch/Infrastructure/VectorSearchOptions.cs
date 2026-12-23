namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;

/// <summary>
/// Settings of the "VectorSearch" configuration section. The defaults are for services on this computer
/// (see ADR-008); Docker Compose overrides the addresses and the corpus folder with VectorSearch__* variables.
/// </summary>
public sealed class VectorSearchOptions
{
    public const string SectionName = "VectorSearch";

    /// <summary>
    /// The lab's local PostgreSQL. The credentials are fixed local development values, not secrets: the database
    /// is bound to loopback and holds only lab data (ADR-008). Never reuse them anywhere else.
    /// </summary>
    public string ConnectionString { get; set; } =
        "Host=127.0.0.1;Port=55432;Database=ai_lab;Username=ai_lab;Password=ai_lab_local;Timeout=5;Command Timeout=50";

    /// <summary>Ollama's address. Set by whoever runs the app, never by the browser.</summary>
    public Uri OllamaBaseUrl { get; set; } = new("http://127.0.0.1:11434");

    /// <summary>The exact model tag; there is no fallback to another tag.</summary>
    public string Model { get; set; } = "embeddinggemma:300m-qat-q4_0";

    /// <summary>The number of values the model returns for each text. Any other number is rejected.</summary>
    public int ExpectedDimensions { get; set; } = 768;

    /// <summary>Kept below nginx's default 60-second proxy timeout, so the lab's own 504 reaches the page.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(45);

    /// <summary>
    /// The folder with corpus.jsonl and manifest.json. A relative path is resolved from the API's content root.
    /// Compose mounts the corpus read-only (ADR-007).
    /// </summary>
    public string CorpusDirectory { get; set; } = "../../../datasets/wikipedia";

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
    /// above <see cref="Timeout"/>: a batch of 32 took about 70 seconds, and one of 64 up to 4.5 minutes, on the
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

    /// <summary>
    /// The address to use as an HttpClient base address. A trailing slash keeps any path of the configured
    /// address when "api/embed" is added to it.
    /// </summary>
    public static Uri WithTrailingSlash(Uri address)
    {
        if (address.AbsolutePath.EndsWith('/')) return address;
        return new UriBuilder(address) { Path = address.AbsolutePath + "/" }.Uri;
    }
}
