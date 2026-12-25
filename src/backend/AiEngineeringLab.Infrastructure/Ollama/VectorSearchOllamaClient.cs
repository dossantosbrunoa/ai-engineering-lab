using AiEngineeringLab.Application.Embeddings;
using AiEngineeringLab.Application.UseCases.VectorSearch;
using AiEngineeringLab.Domain.Embeddings;
using AiEngineeringLab.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Infrastructure.Ollama;

/// <summary>
/// Embeds the passages with EmbeddingGemma's document instruction and the learner's search text with its query
/// instruction, and reads the model digest. <see cref="OllamaEmbeddings"/> sends the requests and checks the answers.
/// </summary>
public sealed class VectorSearchOllamaClient(
    HttpClient httpClient,
    IOptions<VectorSearchOptions> options,
    ILogger<VectorSearchOllamaClient> logger) : IVectorSearchOllamaClient
{
    private readonly OllamaEmbeddings embeddings = new(httpClient, options.Value, logger);

    /// <summary>
    /// Sends all texts in one request. The background loading passes its own, longer time limit, since a large batch
    /// takes minutes on a CPU; otherwise <see cref="OllamaEmbeddingOptions.Timeout"/> applies.
    /// </summary>
    public Task<EmbeddingBatchResult> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken, TimeSpan? timeout = null) =>
        embeddings.EmbedAsync(EmbeddingFormats.DocumentPrefix, texts, timeout ?? options.Value.Timeout, cancellationToken);

    public Task<EmbeddingBatchResult> EmbedQueryAsync(string text, CancellationToken cancellationToken) =>
        embeddings.EmbedAsync(EmbeddingFormats.QueryPrefix, [text], options.Value.Timeout, cancellationToken);

    public Task<ModelDigestResult> GetModelDigestAsync(CancellationToken cancellationToken) => embeddings.GetModelDigestAsync(cancellationToken);
}
