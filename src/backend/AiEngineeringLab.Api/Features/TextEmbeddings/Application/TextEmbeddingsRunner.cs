using AiEngineeringLab.Api.Features.TextEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TextEmbeddings.Endpoints;
using AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure;
using AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure.Ollama;
using AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure.Ollama.Results;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.TextEmbeddings.Application;

/// <summary>The response, or the stable error code to send back.</summary>
public sealed record TextEmbeddingsOutcome(TextEmbeddingsResponse? Response, string? ErrorCode);

/// <summary>Gets the embeddings of both texts from the model, checks them and compares them.</summary>
public sealed class TextEmbeddingsRunner(
    TextEmbeddingsOllamaClient client,
    IOptions<TextEmbeddingsOptions> options,
    ILogger<TextEmbeddingsRunner> logger)
{
    /// <summary>Expects a request that passed <see cref="TextEmbeddingsValidator"/>.</summary>
    public async Task<TextEmbeddingsOutcome> RunAsync(TextEmbeddingsRequest request, CancellationToken cancellationToken)
    {
        var result = await client.EmbedAsync(request.TextA!, request.TextB!, cancellationToken);
        if (result.ErrorCode is { } errorCode) return new(null, errorCode);

        var settings = options.Value;
        if (!IsValid(result, settings))
        {
            logger.LogWarning(
                "Ollama returned {Count} embeddings from model {Model}; expected 2 from {ExpectedModel} with {Dimensions} finite, nonzero values",
                result.Embeddings?.Count, result.Model, settings.Model, settings.ExpectedDimensions);
            return new(null, TextEmbeddingsErrorCodes.InvalidResponse);
        }

        var (embeddingA, embeddingB) = (result.Embeddings![0], result.Embeddings[1]);
        var similarity = CosineSimilarity.Calculate(embeddingA, embeddingB);
        return new(new TextEmbeddingsResponse(settings.Model, embeddingA.Length, embeddingA, embeddingB, similarity), null);
    }

    /// <summary>Exactly two vectors from the configured model, with the expected size, finite values and some direction.</summary>
    private static bool IsValid(OllamaEmbeddingResult result, TextEmbeddingsOptions settings) =>
        result.Model == settings.Model &&
        result.Embeddings is { Count: 2 } embeddings &&
        embeddings.All(vector =>
            vector is not null &&
            vector.Length == settings.ExpectedDimensions &&
            vector.All(float.IsFinite) &&
            vector.Any(value => value != 0));
}
