namespace AiEngineeringLab.Application.UseCases.TextEmbeddings;

/// <summary>The vectors of both texts, unchanged, and their cosine similarity, not rounded.</summary>
public sealed record TextEmbeddingsResult(string Model, float[] EmbeddingA, float[] EmbeddingB, double CosineSimilarity);
