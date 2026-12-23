namespace AiEngineeringLab.Api.Features.TextEmbeddings.Domain;

/// <summary>The instruction EmbeddingGemma receives before each text.</summary>
public static class EmbeddingFormats
{
    /// <summary>
    /// EmbeddingGemma's input format for comparing two texts (semantic similarity), from its model card.
    /// Both texts get exactly the same prefix, whatever the language of the page.
    /// </summary>
    public const string SimilarityPrefix = "task: sentence similarity | query: ";
}
