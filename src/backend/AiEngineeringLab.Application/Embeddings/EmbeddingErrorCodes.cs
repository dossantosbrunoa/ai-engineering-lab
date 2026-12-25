namespace AiEngineeringLab.Application.Embeddings;

/// <summary>Why a model gave no embeddings. The labs that use embeddings send these same codes to the page.</summary>
public static class EmbeddingErrorCodes
{
    public const string ServiceUnavailable = "EMBEDDING_SERVICE_UNAVAILABLE";
    public const string ModelNotAvailable = "EMBEDDING_MODEL_NOT_AVAILABLE";
    public const string Timeout = "EMBEDDING_TIMEOUT";
    public const string InvalidResponse = "INVALID_EMBEDDING_RESPONSE";
    public const string Failed = "EMBEDDING_FAILED";
}
