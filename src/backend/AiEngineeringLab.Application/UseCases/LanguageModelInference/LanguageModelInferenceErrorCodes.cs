namespace AiEngineeringLab.Application.UseCases.LanguageModelInference;

/// <summary>Stable error codes; the page translates them.</summary>
public static class LanguageModelInferenceErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string InvalidText = "INVALID_TEXT";
    public const string SelectionUnsupported = "SELECTION_UNSUPPORTED";
    public const string TemperatureOutOfRange = "TEMPERATURE_OUT_OF_RANGE";
    public const string SeedOutOfRange = "SEED_OUT_OF_RANGE";
    public const string MaxNewTokensOutOfRange = "MAX_NEW_TOKENS_OUT_OF_RANGE";
    public const string OperationBusy = "OPERATION_BUSY";
    public const string ServiceUnavailable = "INFERENCE_SERVICE_UNAVAILABLE";
    public const string ModelNotAvailable = "INFERENCE_MODEL_NOT_AVAILABLE";
    public const string Timeout = "INFERENCE_TIMEOUT";
    public const string InvalidResponse = "INVALID_INFERENCE_RESPONSE";
    public const string InferenceFailed = "INFERENCE_FAILED";
    public const string Failed = "LANGUAGE_MODEL_INFERENCE_FAILED";
}
