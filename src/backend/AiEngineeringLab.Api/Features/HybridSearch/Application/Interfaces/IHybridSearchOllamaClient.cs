using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;

/// <summary>
/// What the lab needs from Ollama: the embeddings of the passages and of the search text, and the model digest. A
/// failure is a stable error code; the caller's cancellation surfaces as an exception.
/// </summary>
public interface IHybridSearchOllamaClient
{
    /// <summary>Embeds the passages, one vector per text. Without <paramref name="timeout"/>, the lab's own applies.</summary>
    Task<EmbeddingBatchResult> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken, TimeSpan? timeout = null);

    /// <summary>Embeds the learner's search text, unchanged.</summary>
    Task<EmbeddingBatchResult> EmbedQueryAsync(string text, CancellationToken cancellationToken);

    /// <summary>The digest of the configured model. It changes when the model files change, even if the tag does not.</summary>
    Task<ModelDigestResult> GetModelDigestAsync(CancellationToken cancellationToken);
}
