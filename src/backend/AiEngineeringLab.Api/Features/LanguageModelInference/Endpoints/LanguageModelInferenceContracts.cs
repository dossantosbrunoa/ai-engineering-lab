using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

namespace AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;

// HTTP JSON contracts for POST /api/labs/language-model-inference/run (LAB-008). Property names are serialized in
// camelCase. Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

/// <summary>
/// What the learner sends. <c>Temperature</c> and <c>Seed</c> are used only for sampling; greedy selection ignores
/// them. <c>Seed</c> is a long so that a number above the allowed range gets SEED_OUT_OF_RANGE, not INVALID_REQUEST.
/// </summary>
public sealed record LanguageModelInferenceRequest(
    string? Text,
    string? Selection,
    double? Temperature,
    long? Seed,
    int? MaxNewTokens);

/// <summary>
/// The model that answered. <c>Validated</c> is true only when the installed digest equals the digest this lab was
/// evaluated with; a different digest is shown as a notice and does not block the run.
/// </summary>
public sealed record InferenceModel(string Tag, string? Digest, string EvaluatedDigest, bool Validated);

public sealed record LanguageModelInferenceResponse(
    InferenceInput Input,
    InferenceSettings Settings,
    InferenceModel Model,
    string GeneratedText,
    IReadOnlyList<InferenceStep> Steps,
    IReadOnlyList<string> TraceWarnings,
    string StopReason,
    string? ReportedStopReason,
    int? GeneratedTokenCount,
    int? PromptTokenCount,
    double? TotalDurationSeconds,
    double? LoadDurationSeconds);
