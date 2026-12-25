namespace AiEngineeringLab.Application.Embeddings;

/// <summary>The digest that identifies the exact model files, or one of <see cref="EmbeddingErrorCodes"/>.</summary>
public sealed record ModelDigestResult(string? Digest, string? ErrorCode);
