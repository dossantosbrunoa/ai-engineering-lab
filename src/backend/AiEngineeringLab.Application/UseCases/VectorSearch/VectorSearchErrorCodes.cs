using AiEngineeringLab.Application.Embeddings;

namespace AiEngineeringLab.Application.UseCases.VectorSearch;

public static class VectorSearchErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string InvalidText = "INVALID_TEXT";
    public const string KOutOfRange = "K_OUT_OF_RANGE";
    public const string SearchEffortOutOfRange = "SEARCH_EFFORT_OUT_OF_RANGE";
    public const string ProbesOutOfRange = "PROBES_OUT_OF_RANGE";
    public const string InvalidMethod = "INVALID_METHOD";
    public const string DatabaseNotPrepared = "DATABASE_NOT_PREPARED";
    public const string CorpusMissing = "CORPUS_MISSING";
    public const string CorpusInvalid = "CORPUS_INVALID";
    public const string CorpusMismatch = "CORPUS_MISMATCH";
    public const string EmbeddingModelChanged = "EMBEDDING_MODEL_CHANGED";
    public const string IndexNotReady = "INDEX_NOT_READY";
    public const string NotEnoughRecords = "NOT_ENOUGH_RECORDS";
    public const string OperationBusy = "OPERATION_BUSY";
    public const string DatabaseUnavailable = "DATABASE_UNAVAILABLE";
    public const string DatabaseTimeout = "DATABASE_TIMEOUT";
    public const string ServiceUnavailable = EmbeddingErrorCodes.ServiceUnavailable;
    public const string ModelNotAvailable = EmbeddingErrorCodes.ModelNotAvailable;
    public const string Timeout = EmbeddingErrorCodes.Timeout;
    public const string InvalidResponse = EmbeddingErrorCodes.InvalidResponse;
    public const string EmbeddingFailed = EmbeddingErrorCodes.Failed;
    public const string Failed = "VECTOR_DATABASE_FAILED";
}
