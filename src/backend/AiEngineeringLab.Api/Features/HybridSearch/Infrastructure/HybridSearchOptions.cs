namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;

/// <summary>
/// Settings of the "HybridSearch" configuration section. The defaults are for services on this computer (ADR-008):
/// the same PostgreSQL database and Ollama as LAB-004. Docker Compose overrides the addresses and the corpus folder
/// with HybridSearch__* variables.
/// </summary>
public sealed class HybridSearchOptions
{
    public const string SectionName = "HybridSearch";

    /// <summary>
    /// The local PostgreSQL shared with LAB-004; this lab keeps everything in its own schema (hybrid_search). The
    /// credentials are fixed local development values, not secrets: the database is bound to loopback and holds only
    /// lab data (ADR-008). Never reuse them anywhere else.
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
    /// The folder with corpus.jsonl, manifest.json and evaluation_queries.json. A relative path is resolved from the
    /// API's content root. Compose mounts the folder read-only (ADR-007).
    /// </summary>
    public string CorpusDirectory { get; set; } = "../../../datasets/wikipedia";

    /// <summary>
    /// Passages sent to Ollama in one call by the background loading; each batch is committed on its own. The value of
    /// LAB-004 since ADR-009. On the development computer (2026-12-09), batches of 32 of this corpus took 10 to 48 s.
    /// </summary>
    public int SeedBatchSize { get; set; } = 32;

    /// <summary>The time limit of one Ollama call of the background loading; no HTTP request waits for it.</summary>
    public TimeSpan SeedTimeout { get; set; } = TimeSpan.FromMinutes(10);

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
