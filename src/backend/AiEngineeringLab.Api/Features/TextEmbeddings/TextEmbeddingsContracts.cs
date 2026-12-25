using AiEngineeringLab.Application.UseCases.TextEmbeddings;

namespace AiEngineeringLab.Api.Features.TextEmbeddings;

// HTTP JSON contracts for POST /api/labs/text-embeddings/run. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record TextEmbeddingsRequest(string? TextA, string? TextB)
{
    public TextEmbeddingsInput ToInput() => new(TextA, TextB);
}

/// <summary>
/// <c>EmbeddingA</c> and <c>EmbeddingB</c> are the vectors returned by the model for TextA and TextB, in that
/// order, unchanged (not rounded and not normalized again). <c>CosineSimilarity</c> is not rounded either.
/// </summary>
public sealed record TextEmbeddingsResponse(
    string Model,
    int Dimensions,
    IReadOnlyList<float> EmbeddingA,
    IReadOnlyList<float> EmbeddingB,
    double CosineSimilarity)
{
    public static TextEmbeddingsResponse From(TextEmbeddingsResult result) =>
        new(result.Model, result.EmbeddingA.Length, result.EmbeddingA, result.EmbeddingB, result.CosineSimilarity);
}
