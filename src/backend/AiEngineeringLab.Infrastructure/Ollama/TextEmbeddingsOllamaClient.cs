using AiEngineeringLab.Application.Embeddings;
using AiEngineeringLab.Application.UseCases.TextEmbeddings;
using AiEngineeringLab.Domain.Embeddings;
using AiEngineeringLab.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Infrastructure.Ollama;

/// <summary>
/// Asks a local Ollama for the embeddings of two texts, both with EmbeddingGemma's similarity instruction, in one
/// request. <see cref="OllamaEmbeddings"/> sends it and checks the answer.
/// </summary>
public sealed class TextEmbeddingsOllamaClient(
    HttpClient httpClient,
    IOptions<TextEmbeddingsOptions> options,
    ILogger<TextEmbeddingsOllamaClient> logger) : ITextEmbeddingsOllamaClient
{
    private readonly OllamaEmbeddings embeddings = new(httpClient, options.Value, logger);

    public Task<EmbeddingBatchResult> EmbedAsync(string textA, string textB, CancellationToken cancellationToken) =>
        embeddings.EmbedAsync(EmbeddingFormats.SimilarityPrefix, [textA, textB], options.Value.Timeout, cancellationToken);
}
