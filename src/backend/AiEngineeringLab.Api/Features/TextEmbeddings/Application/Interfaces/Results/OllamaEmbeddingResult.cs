namespace AiEngineeringLab.Api.Features.TextEmbeddings.Application.Interfaces.Results;

/// <summary>What Ollama answered, already checked: the model name and one vector per text, or a stable error code.</summary>
public sealed record OllamaEmbeddingResult(string? Model, IReadOnlyList<float[]>? Embeddings, string? ErrorCode)
{
    public static OllamaEmbeddingResult Failure(string errorCode) => new(null, null, errorCode);
}
