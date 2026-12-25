namespace AiEngineeringLab.Application.UseCases.Vectorization;

public static class VectorizationErrorCodes
{
    public const string DocumentsRequired = "DOCUMENTS_REQUIRED";
    public const string TooManyDocuments = "TOO_MANY_DOCUMENTS";
    public const string DocumentRequired = "DOCUMENT_REQUIRED";
    public const string DocumentTooLong = "DOCUMENT_TOO_LONG";
    public const string InvalidUnicode = "INVALID_UNICODE";
    public const string StrategyRequired = "STRATEGY_REQUIRED";
    public const string StrategyUnsupported = "STRATEGY_UNSUPPORTED";
    public const string NgramSizeRequired = "NGRAM_SIZE_REQUIRED";
    public const string NgramSizeOutOfRange = "NGRAM_SIZE_OUT_OF_RANGE";
    public const string VectorizationFailed = "VECTORIZATION_FAILED";
}
