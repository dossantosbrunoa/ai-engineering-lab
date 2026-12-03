namespace AiEngineeringLab.Api.Features.TextEmbeddings;

// HTTP JSON contracts for POST /api/labs/text-embeddings/run. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record TextEmbeddingsRequest(string? TextA, string? TextB);

/// <summary>
/// <c>EmbeddingA</c> and <c>EmbeddingB</c> are the vectors returned by the model for TextA and TextB, in that
/// order, unchanged (not rounded and not normalized again). <c>CosineSimilarity</c> is not rounded either.
/// </summary>
public sealed record TextEmbeddingsResponse(
    string Model,
    int Dimensions,
    IReadOnlyList<float> EmbeddingA,
    IReadOnlyList<float> EmbeddingB,
    double CosineSimilarity);

public static class TextEmbeddingsLimits
{
    /// <summary>
    /// Chosen so that even text made only of rare characters fits the model's 2K input limit, so the
    /// lab never needs to explain how the model splits text (see the LAB-003 specification).
    /// </summary>
    public const int MaxTextLength = 600;

    public const long MaxRequestBodyBytes = 32 * 1024;
}

public static class TextEmbeddingsErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string InvalidText = "INVALID_TEXT";
    public const string ServiceUnavailable = "EMBEDDING_SERVICE_UNAVAILABLE";
    public const string ModelNotAvailable = "EMBEDDING_MODEL_NOT_AVAILABLE";
    public const string Timeout = "EMBEDDING_TIMEOUT";
    public const string InvalidResponse = "INVALID_EMBEDDING_RESPONSE";
    public const string Failed = "EMBEDDING_FAILED";
}
