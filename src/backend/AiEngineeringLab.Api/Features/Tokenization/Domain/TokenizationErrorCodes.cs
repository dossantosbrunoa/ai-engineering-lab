namespace AiEngineeringLab.Api.Features.Tokenization.Domain;

public static class TokenizationErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string InvalidUnicode = "INVALID_UNICODE";
    public const string TokenizationFailed = "TOKENIZATION_FAILED";
}
