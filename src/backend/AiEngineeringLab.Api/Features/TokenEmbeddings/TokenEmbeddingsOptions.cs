namespace AiEngineeringLab.Api.Features.TokenEmbeddings;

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

/// <summary>
/// The one checkpoint this lab supports (ADR-010): the values the loader requires, and how much of it runs.
/// Production uses <see cref="Qwen3_0_6B_Base"/>; tests replace it with the shape of their tiny checkpoint.
/// </summary>
public sealed record ModelSpec(
    string Name,
    string Revision,
    int HiddenSize,
    int AttentionHeads,
    int KeyValueHeads,
    int HeadDim,
    int IntermediateSize,
    int LayersTotal,
    int LayersRun,
    int VocabularyRows,
    int ValidIdCount,
    long SafetensorsSize)
{
    /// <summary>
    /// Qwen/Qwen3-0.6B-Base at the pinned revision. Valid IDs are 0 to 151668 (151,643 vocabulary entries and 26
    /// added tokens); table rows 151,669 to 151,935 are padding and are never read.
    /// </summary>
    public static ModelSpec Qwen3_0_6B_Base { get; } = new(
        Name: "Qwen3-0.6B-Base",
        Revision: "da87bfb608c14b7cf20ba1ce41287e8de496c0cd",
        HiddenSize: 1024,
        AttentionHeads: 16,
        KeyValueHeads: 8,
        HeadDim: 128,
        IntermediateSize: 3072,
        LayersTotal: 28,
        LayersRun: 8,
        VocabularyRows: 151_936,
        ValidIdCount: 151_669,
        SafetensorsSize: 1_192_135_096);

    public ModelIdentity Identity => new(Name, Revision, LayersRun, LayersTotal, HiddenSize);
}
