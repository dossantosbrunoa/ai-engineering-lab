using AiEngineeringLab.Application.Embeddings;

namespace AiEngineeringLab.Application.HybridRetrieval;

/// <summary>The stable reasons why the collection cannot be loaded or searched.</summary>
public static class HybridRetrievalErrorCodes
{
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

    /// <summary>Any other failure. The code has the name of the lab that had this code first.</summary>
    public const string Failed = "HYBRID_SEARCH_FAILED";
}
