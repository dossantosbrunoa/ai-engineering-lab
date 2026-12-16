namespace AiEngineeringLab.Api.Features.LanguageModelInference;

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

/// <summary>The request after validation. For greedy selection, temperature and seed are null.</summary>
public sealed record InferenceInput(string Text, string Selection, double? Temperature, long? Seed, int MaxNewTokens);

/// <summary>The values actually sent to Ollama, so every result shows the settings it was produced with.</summary>
public sealed record InferenceSettings(
    double Temperature,
    long Seed,
    int MaxNewTokens,
    int TopLogprobs,
    int TopK,
    double TopP,
    double MinP,
    double RepeatPenalty,
    int ContextLength);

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

public static class InferenceSelections
{
    public const string Greedy = "greedy";
    public const string Sampling = "sampling";
}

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

/// <summary>The bounds of the specification (LAB-008 "Inputs and parameters") and the fixed upstream options.</summary>
public static class InferenceLimits
{
    public const int MaxTextLength = 300;
    public const double MinTemperature = 0.1;
    public const double MaxTemperature = 1.0;
    public const long MinSeed = 0;
    public const long MaxSeed = int.MaxValue;
    public const int MinNewTokens = 1;
    public const int MaxNewTokens = 16;

    /// <summary>The seed sent for greedy selection; it has no effect at temperature 0.</summary>
    public const long GreedySeed = 42;

    public const int TopLogprobs = 5;
    public const int TopK = 20;
    public const double TopP = 0.95;
    public const double MinP = 0;
    public const double RepeatPenalty = 1;
    public const int ContextLength = 4096;

    public const long MaxRequestBodyBytes = 32 * 1024;
}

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
