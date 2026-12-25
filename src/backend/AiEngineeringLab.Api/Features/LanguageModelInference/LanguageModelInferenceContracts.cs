using AiEngineeringLab.Application.UseCases.LanguageModelInference;
using AiEngineeringLab.Domain.LanguageModelInference;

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
    int? MaxNewTokens)
{
    public LanguageModelInferenceInput ToInput() => new(Text, Selection, Temperature, Seed, MaxNewTokens);
}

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
    double? LoadDurationSeconds)
{
    public static LanguageModelInferenceResponse From(LanguageModelInferenceResult result)
    {
        var trace = result.Trace;
        return new(
            result.Input,
            result.Settings,
            result.Model,
            trace.Text,
            trace.Steps,
            trace.Warnings,
            trace.StopReason,
            trace.ReportedStopReason,
            trace.TokenCount,
            trace.PromptTokenCount,
            trace.TotalSeconds,
            trace.LoadSeconds);
    }
}
