namespace AiEngineeringLab.Domain.Embeddings;

/// <summary>
/// The instructions EmbeddingGemma receives before each text, from its model card. The prefixes are what is sent; the
/// profiles are the names stored with the vectors and shown in the labs.
/// </summary>
public static class EmbeddingFormats
{
    /// <summary>
    /// EmbeddingGemma's input format for comparing two texts (semantic similarity).
    /// Both texts get exactly the same prefix, whatever the language of the page.
    /// </summary>
    public const string SimilarityPrefix = "task: sentence similarity | query: ";

    /// <summary>
    /// EmbeddingGemma's input format for documents that will be stored and searched (its model card's
    /// "Retrieval (Document)" prompt), with no title. Every stored passage gets exactly this profile.
    /// </summary>
    public const string DocumentProfile = "title: none | text: {content}";

    public const string DocumentPrefix = "title: none | text: ";

    /// <summary>
    /// EmbeddingGemma's input format for the text a search looks for (its model card's "Retrieval (Query)" prompt).
    /// The search text and the stored passages get different instructions, as the model card recommends for retrieval.
    /// </summary>
    public const string QueryProfile = "task: search result | query: {content}";

    public const string QueryPrefix = "task: search result | query: ";
}
