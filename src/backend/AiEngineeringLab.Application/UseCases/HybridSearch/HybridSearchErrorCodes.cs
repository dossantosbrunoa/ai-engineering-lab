using AiEngineeringLab.Application.Embeddings;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

public static class HybridSearchErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string InvalidText = "INVALID_TEXT";
    public const string KOutOfRange = "K_OUT_OF_RANGE";
    public const string DatabaseNotPrepared = "DATABASE_NOT_PREPARED";
    public const string CorpusMissing = "CORPUS_MISSING";
    public const string CorpusInvalid = "CORPUS_INVALID";
    public const string CorpusMismatch = "CORPUS_MISMATCH";
    public const string CollectionIncomplete = "COLLECTION_INCOMPLETE";
    public const string EmbeddingModelChanged = "EMBEDDING_MODEL_CHANGED";
    public const string OperationBusy = "OPERATION_BUSY";
    public const string DatabaseUnavailable = "DATABASE_UNAVAILABLE";
    public const string DatabaseTimeout = "DATABASE_TIMEOUT";
    public const string ServiceUnavailable = EmbeddingErrorCodes.ServiceUnavailable;
    public const string ModelNotAvailable = EmbeddingErrorCodes.ModelNotAvailable;
    public const string Timeout = EmbeddingErrorCodes.Timeout;
    public const string InvalidResponse = EmbeddingErrorCodes.InvalidResponse;
    public const string EmbeddingFailed = EmbeddingErrorCodes.Failed;
    public const string Failed = "HYBRID_SEARCH_FAILED";
}
