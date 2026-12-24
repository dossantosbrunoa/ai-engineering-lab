namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>Why a generation ended, as the page shows it.</summary>
public static class InferenceStopReasons
{
    public const string Length = "length";
    public const string Stop = "stop";
    public const string Unknown = "unknown";
}
