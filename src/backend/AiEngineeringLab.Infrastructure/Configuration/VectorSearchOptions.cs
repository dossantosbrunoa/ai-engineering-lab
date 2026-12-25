namespace AiEngineeringLab.Infrastructure.Configuration;

/// <summary>
/// Where the database, Ollama and the corpus of LAB-004 are, from the "VectorSearch" configuration section. The defaults
/// are for services on this computer (see ADR-008); Docker Compose overrides the addresses and the corpus folder with
/// VectorSearch__* variables.
/// </summary>
public sealed class VectorSearchOptions : OllamaEmbeddingOptions
{
    /// <summary>
    /// The lab's local PostgreSQL. The credentials are fixed local development values, not secrets: the database
    /// is bound to loopback and holds only lab data (ADR-008). Never reuse them anywhere else.
    /// </summary>
    public string ConnectionString { get; set; } =
        "Host=127.0.0.1;Port=55432;Database=ai_lab;Username=ai_lab;Password=ai_lab_local;Timeout=5;Command Timeout=50";

    /// <summary>
    /// The folder with corpus.jsonl and manifest.json. A relative path is resolved from the API's content root.
    /// Compose mounts the corpus read-only (ADR-007).
    /// </summary>
    public string CorpusDirectory { get; set; } = "../../../datasets/wikipedia";
}
