namespace AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;

/// <summary>The vectors Ollama returned, one per text in the same order, or a stable error code.</summary>
public sealed record EmbeddingBatchResult(IReadOnlyList<float[]>? Embeddings, string? ErrorCode)
{
    public static EmbeddingBatchResult Failure(string errorCode) => new(null, errorCode);
}
