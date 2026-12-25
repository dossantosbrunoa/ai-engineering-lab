using AiEngineeringLab.Application.Embeddings;

namespace AiEngineeringLab.Application.UseCases.TextEmbeddings;

/// <summary>What the lab needs from Ollama: the embeddings of two texts.</summary>
public interface ITextEmbeddingsOllamaClient
{
    /// <summary>
    /// The embeddings of both texts, already checked, or a stable error code. Applies the lab's own time limit; the
    /// caller's cancellation surfaces as an exception, never as an error code.
    /// </summary>
    Task<EmbeddingBatchResult> EmbedAsync(string textA, string textB, CancellationToken cancellationToken);
}
