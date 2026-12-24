namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>
/// What one run generated: the text, one step per token reported, and the counts and times the runtime gave. The
/// counts, the durations and the reported stop reason are null when they were not reported.
/// </summary>
public sealed record InferenceTrace(
    string Text,
    IReadOnlyList<InferenceStep> Steps,
    string? ReportedStopReason,
    int? TokenCount,
    int? PromptTokenCount,
    double? TotalSeconds,
    double? LoadSeconds)
{
    // Why a generation ended, as the page shows it.
    public const string StoppedByLength = "length";
    public const string StoppedByModel = "stop";
    public const string UnknownStopReason = "unknown";

    /// <summary>The warning about the whole trace. The page translates it.</summary>
    public const string CountMismatchWarning = "countMismatch";

    /// <summary>The reported reason when the lab knows it; anything else is unknown, never guessed.</summary>
    public string StopReason => ReportedStopReason is StoppedByLength or StoppedByModel ? ReportedStopReason : UnknownStopReason;

    /// <summary>
    /// Warnings about the whole trace. The runtime counts tokens; a step that ends inside a character is merged with the
    /// next one, and stop tokens are counted but not returned. The difference cannot say which steps are affected, only
    /// that some are.
    /// </summary>
    public IReadOnlyList<string> Warnings => TokenCount is { } count && count != Steps.Count ? [CountMismatchWarning] : [];
}
