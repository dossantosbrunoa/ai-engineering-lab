using AiEngineeringLab.Application.Embeddings;

namespace AiEngineeringLab.Application.UseCases.TextEmbeddings;

public static class TextEmbeddingsErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string InvalidText = "INVALID_TEXT";
    public const string ServiceUnavailable = EmbeddingErrorCodes.ServiceUnavailable;
    public const string ModelNotAvailable = EmbeddingErrorCodes.ModelNotAvailable;
    public const string Timeout = EmbeddingErrorCodes.Timeout;
    public const string InvalidResponse = EmbeddingErrorCodes.InvalidResponse;
    public const string Failed = EmbeddingErrorCodes.Failed;
}
