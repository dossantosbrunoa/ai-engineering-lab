using AiEngineeringLab.Api.Features.TextEmbeddings.Application.Interfaces;
using AiEngineeringLab.Api.Features.TextEmbeddings.Application.Results;
using AiEngineeringLab.Api.Features.TextEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TextEmbeddings.Endpoints;

namespace AiEngineeringLab.Api.Features.TextEmbeddings.Application;

/// <summary>Gets the embeddings of both texts from the model and compares them.</summary>
public sealed class TextEmbeddingsRunner(ITextEmbeddingsOllamaClient client)
{
    /// <summary>Expects a request that passed <see cref="TextEmbeddingsValidator"/>.</summary>
    public async Task<TextEmbeddingsOutcome> RunAsync(TextEmbeddingsRequest request, CancellationToken cancellationToken)
    {
        var result = await client.EmbedAsync(request.TextA!, request.TextB!, cancellationToken);
        if (result.ErrorCode is { } errorCode) return new(null, errorCode);

        var (embeddingA, embeddingB) = (result.Embeddings![0], result.Embeddings[1]);
        var similarity = CosineSimilarity.Calculate(embeddingA, embeddingB);
        return new(new TextEmbeddingsResponse(result.Model!, embeddingA.Length, embeddingA, embeddingB, similarity), null);
    }
}
