namespace AiEngineeringLab.Application.UseCases.TokenEmbeddings;

/// <summary>What the calculation needs from the "TokenEmbeddings" configuration section (ADR-010).</summary>
public sealed class TokenEmbeddingsSettings
{
    public const string SectionName = "TokenEmbeddings";

    /// <summary>
    /// The whole Run layers request, the first model load included. Kept below nginx's default 60-second proxy
    /// timeout, so the lab's own COMPUTATION_TIMEOUT reaches the page. It differs from the 45 s of LAB-003 to LAB-005
    /// on purpose: those limits cover HTTP calls to Ollama, this one covers CPU work in this process.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(50);

    /// <summary>Threads one calculation may use, so it leaves CPU for the other labs and for Ollama.</summary>
    public int MaxDegreeOfParallelism { get; set; } = 2;
}
