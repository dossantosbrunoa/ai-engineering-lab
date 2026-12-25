namespace AiEngineeringLab.Application.Embeddings;

/// <summary>The vectors of a model, one per text in the same order, or one of <see cref="EmbeddingErrorCodes"/>.</summary>
public sealed record EmbeddingBatchResult(IReadOnlyList<float[]>? Embeddings, string? ErrorCode)
{
    public static EmbeddingBatchResult Success(IReadOnlyList<float[]> embeddings) => new(embeddings, null);

    public static EmbeddingBatchResult Failure(string errorCode) => new(null, errorCode);
}
