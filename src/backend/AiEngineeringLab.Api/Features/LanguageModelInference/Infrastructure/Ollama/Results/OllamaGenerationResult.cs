using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

namespace AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure.Ollama.Results;

/// <summary>
/// The installed digest and what Ollama generated, already checked, or a stable error code. The counts, the durations
/// and the stop reason are null when Ollama did not report them.
/// </summary>
public sealed record OllamaGenerationResult(
    string? ErrorCode,
    string? Digest,
    string Text,
    IReadOnlyList<ReportedToken> Tokens,
    string? StopReason,
    int? TokenCount,
    int? PromptTokenCount,
    double? TotalSeconds,
    double? LoadSeconds)
{
    public static OllamaGenerationResult Failure(string errorCode) => new(errorCode, null, string.Empty, [], null, null, null, null, null);
}
