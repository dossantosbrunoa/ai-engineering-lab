using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Domain.Embeddings;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Application.UseCases.TextEmbeddings;

/// <summary>Gets the embeddings of both texts from the model and compares them.</summary>
public sealed class TextEmbeddingsUseCase(ITextEmbeddingsOllamaClient client, IOptions<TextEmbeddingsSettings> settings)
{
    /// <summary>Expects an input that passed <see cref="TextEmbeddingsValidator"/>.</summary>
    public async Task<Outcome<TextEmbeddingsResult>> RunAsync(TextEmbeddingsInput input, CancellationToken cancellationToken)
    {
        var result = await client.EmbedAsync(input.TextA!, input.TextB!, cancellationToken);
        if (result.ErrorCode is { } errorCode) return Outcome<TextEmbeddingsResult>.Failure(errorCode);

        var (embeddingA, embeddingB) = (result.Embeddings![0], result.Embeddings[1]);
        var similarity = CosineSimilarity.Calculate(embeddingA, embeddingB);
        return Outcome<TextEmbeddingsResult>.Success(new TextEmbeddingsResult(settings.Value.Model, embeddingA, embeddingB, similarity));
    }
}
