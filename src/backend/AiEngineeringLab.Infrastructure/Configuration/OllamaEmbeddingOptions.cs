namespace AiEngineeringLab.Infrastructure.Configuration;

/// <summary>
/// How a lab gets embeddings from Ollama. Each lab has its own configuration section with these settings. The defaults
/// are for an Ollama installed on this computer; Docker Compose overrides the address.
/// </summary>
public abstract class OllamaEmbeddingOptions
{
    /// <summary>Ollama's address. Set by whoever runs the app, never by the browser.</summary>
    public Uri OllamaBaseUrl { get; set; } = new("http://127.0.0.1:11434");

    /// <summary>The exact model tag; there is no fallback to another tag.</summary>
    public string Model { get; set; } = "embeddinggemma:300m-qat-q4_0";

    /// <summary>The number of values the model returns for each text. Any other number is rejected.</summary>
    public int ExpectedDimensions { get; set; } = 768;

    /// <summary>Kept below nginx's default 60-second proxy timeout, so the lab's own 504 reaches the page.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(45);
}
