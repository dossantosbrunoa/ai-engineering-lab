namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure;

/// <summary>
/// Settings of the "TokenEmbeddings" configuration section (ADR-010). Docker Compose sets the folder with
/// TokenEmbeddings__ModelDirectory. None of them is shown to the learner or sent by the browser.
/// </summary>
public sealed class TokenEmbeddingsOptions
{
    public const string SectionName = "TokenEmbeddings";

    /// <summary>
    /// The folder with the files downloaded by models/qwen3-0.6b-base/prepare_model.mjs. A relative path is resolved
    /// against the API's content root.
    /// </summary>
    public string ModelDirectory { get; set; } = "../../../models/qwen3-0.6b-base";

    /// <summary>
    /// The whole Run layers request, the first model load included. Kept below nginx's default 60-second proxy
    /// timeout, so the lab's own COMPUTATION_TIMEOUT reaches the page. It differs from the 45 s of LAB-003 to LAB-005
    /// on purpose: those limits cover HTTP calls to Ollama, this one covers CPU work in this process.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(50);

    /// <summary>Threads one calculation may use, so it leaves CPU for the other labs and for Ollama.</summary>
    public int MaxDegreeOfParallelism { get; set; } = 2;
}
