using AiEngineeringLab.Application.HybridRetrieval;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>The public codes of the lab: those of its input and those of the capability that it uses.</summary>
public static class HybridSearchErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string InvalidText = "INVALID_TEXT";
    public const string KOutOfRange = "K_OUT_OF_RANGE";
    public const string DatabaseNotPrepared = HybridRetrievalErrorCodes.DatabaseNotPrepared;
    public const string CorpusMissing = HybridRetrievalErrorCodes.CorpusMissing;
    public const string CorpusInvalid = HybridRetrievalErrorCodes.CorpusInvalid;
    public const string CorpusMismatch = HybridRetrievalErrorCodes.CorpusMismatch;
    public const string CollectionIncomplete = HybridRetrievalErrorCodes.CollectionIncomplete;
    public const string EmbeddingModelChanged = HybridRetrievalErrorCodes.EmbeddingModelChanged;
    public const string OperationBusy = HybridRetrievalErrorCodes.OperationBusy;
    public const string DatabaseUnavailable = HybridRetrievalErrorCodes.DatabaseUnavailable;
    public const string DatabaseTimeout = HybridRetrievalErrorCodes.DatabaseTimeout;
    public const string ServiceUnavailable = HybridRetrievalErrorCodes.ServiceUnavailable;
    public const string ModelNotAvailable = HybridRetrievalErrorCodes.ModelNotAvailable;
    public const string Timeout = HybridRetrievalErrorCodes.Timeout;
    public const string InvalidResponse = HybridRetrievalErrorCodes.InvalidResponse;
    public const string EmbeddingFailed = HybridRetrievalErrorCodes.EmbeddingFailed;
    public const string Failed = HybridRetrievalErrorCodes.Failed;
}
