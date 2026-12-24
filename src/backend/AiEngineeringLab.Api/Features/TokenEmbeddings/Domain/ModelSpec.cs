namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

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

/// <summary>Which model produced the result, and how much of it runs (8 of 28 layers).</summary>
public sealed record ModelIdentity(string Name, string Revision, int LayersRun, int LayersTotal, int Dimension);
