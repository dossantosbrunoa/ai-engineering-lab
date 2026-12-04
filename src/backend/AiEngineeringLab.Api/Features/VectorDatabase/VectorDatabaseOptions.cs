namespace AiEngineeringLab.Api.Features.VectorDatabase;

/// <summary>
/// Settings of the "VectorDatabase" configuration section. The defaults are for services on this computer
/// (see ADR-008); Docker Compose overrides the addresses and the corpus folder with VectorDatabase__* variables.
/// </summary>
public sealed class VectorDatabaseOptions
{
    public const string SectionName = "VectorDatabase";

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
    public string CorpusDirectory { get; set; } = "../../../datasets/vector-database/candidate-100-filtered";

    /// <summary>
    /// Passages embedded per seed request, chosen so one request stays well below the 45-second limit on a CPU. On
    /// the development machine, batches of 32 took 98 to 170 seconds, and batches of 4 took 8 to 20 seconds in the
    /// verification but up to 43 seconds through the API (model loading and other programs); 2 halves that.
    /// </summary>
    public int SeedBatchSize { get; set; } = 2;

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
