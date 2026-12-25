namespace AiEngineeringLab.Application.UseCases.TokenEmbeddings;

/// <summary>Stable error codes; the page translates them.</summary>
public static class TokenEmbeddingsErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string TooManyTokens = "TOO_MANY_TOKENS";
    public const string PositionOutOfRange = "POSITION_OUT_OF_RANGE";
    public const string PositionZeroNotAllowed = "POSITION_ZERO_NOT_ALLOWED";
    public const string TokenIdsDiffer = "TOKEN_IDS_DIFFER";
    public const string ModelFilesMissing = "MODEL_FILES_MISSING";
    public const string ModelFilesInvalid = "MODEL_FILES_INVALID";
    public const string OperationBusy = "OPERATION_BUSY";
    public const string ComputationTimeout = "COMPUTATION_TIMEOUT";
    public const string Failed = "TOKEN_EMBEDDINGS_FAILED";
}
