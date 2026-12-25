namespace AiEngineeringLab.Infrastructure.Configuration;

/// <summary>
/// Where the database, Ollama and the corpus of LAB-005 are, from the "HybridSearch" configuration section. The defaults
/// are for services on this computer (ADR-008): the same PostgreSQL database and Ollama as LAB-004. Docker Compose
/// overrides the addresses and the corpus folder with HybridSearch__* variables.
/// </summary>
public sealed class HybridSearchOptions : OllamaEmbeddingOptions
{
    /// <summary>
    /// The local PostgreSQL shared with LAB-004; this lab keeps everything in its own schema (hybrid_search). The
    /// credentials are fixed local development values, not secrets: the database is bound to loopback and holds only
    /// lab data (ADR-008). Never reuse them anywhere else.
    /// </summary>
    public string ConnectionString { get; set; } =
        "Host=127.0.0.1;Port=55432;Database=ai_lab;Username=ai_lab;Password=ai_lab_local;Timeout=5;Command Timeout=50";

    /// <summary>
    /// The folder with corpus.jsonl, manifest.json and evaluation_queries.json. A relative path is resolved from the
    /// API's content root. Compose mounts the folder read-only (ADR-007).
    /// </summary>
    public string CorpusDirectory { get; set; } = "../../../datasets/wikipedia";
}
