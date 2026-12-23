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

/// <summary>A token as Ollama reported it. <c>Probability</c> = exp(<c>LogProbability</c>), not rounded.</summary>
public sealed record InferenceCandidate(string Text, IReadOnlyList<int>? Bytes, double LogProbability, double Probability);

/// <summary>
/// One generation step: the chosen piece, the candidates in the order reported, the chosen piece's position among
/// them (null when it is outside the list or cannot be told apart), the probability of the tokens not shown (null
/// when the step's numbers are invalid) and the warnings about incomplete data.
/// </summary>
public sealed record InferenceStep(
    int Index,
    string Text,
    IReadOnlyList<int>? Bytes,
    double LogProbability,
    double Probability,
    IReadOnlyList<InferenceCandidate> Candidates,
    int? SelectedRank,
    double? OtherProbability,
    IReadOnlyList<string> Warnings);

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

public static class InferenceStopReasons
{
    public const string Length = "length";
    public const string Stop = "stop";
    public const string Unknown = "unknown";
}

/// <summary>Warnings about data the runtime reported incompletely. The page translates them.</summary>
public static class InferenceWarnings
{
    public const string ReplacementCharacter = "replacementCharacter";
    public const string EmptyPiece = "emptyPiece";
    public const string AmbiguousSelection = "ambiguousSelection";
    public const string InvalidProbability = "invalidProbability";
    public const string CountMismatch = "countMismatch";
}
