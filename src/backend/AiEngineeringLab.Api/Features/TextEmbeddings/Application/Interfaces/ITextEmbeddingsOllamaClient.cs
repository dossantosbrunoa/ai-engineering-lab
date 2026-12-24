using AiEngineeringLab.Api.Features.TextEmbeddings.Application.Interfaces.Results;

namespace AiEngineeringLab.Api.Features.TextEmbeddings.Application.Interfaces;

/// <summary>What the lab needs from Ollama: the embeddings of two texts.</summary>
public interface ITextEmbeddingsOllamaClient
{
    /// <summary>
    /// The embeddings of both texts, already checked, or a stable error code. Applies the lab's own time limit; the
    /// caller's cancellation surfaces as an exception, never as an error code.
    /// </summary>
    Task<OllamaEmbeddingResult> EmbedAsync(string textA, string textB, CancellationToken cancellationToken);
}
