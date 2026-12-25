namespace AiEngineeringLab.Application.UseCases.TextEmbeddings;

/// <summary>What the use case needs from the "TextEmbeddings" configuration section.</summary>
public sealed class TextEmbeddingsSettings
{
    public const string SectionName = "TextEmbeddings";

    /// <summary>The exact model tag; there is no fallback to another tag.</summary>
    public string Model { get; set; } = "embeddinggemma:300m-qat-q4_0";
}
