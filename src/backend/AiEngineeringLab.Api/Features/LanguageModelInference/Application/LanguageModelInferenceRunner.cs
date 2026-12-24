using AiEngineeringLab.Api.Features.LanguageModelInference.Application.Interfaces;
using AiEngineeringLab.Api.Features.LanguageModelInference.Application.Results;
using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;
using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;
using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.LanguageModelInference.Application;

/// <summary>
/// One run: decides the decoding settings, asks Ollama for the continuation, checks whether the installed model is the
/// evaluated one and builds the response from the <see cref="InferenceTrace"/>. The caller holds the lab's
/// <see cref="OperationGate"/>, and its token carries the time budget and the learner's cancellation.
/// </summary>
public sealed class LanguageModelInferenceRunner(
    ILanguageModelInferenceOllamaClient ollama,
    IOptions<LanguageModelInferenceOptions> options)
{
    /// <summary>Expects an input from <see cref="LanguageModelInferenceValidator"/>.</summary>
    public async Task<LanguageModelInferenceOutcome> RunAsync(InferenceInput input, CancellationToken cancellationToken)
    {
        var config = options.Value;
        var settings = InferenceSettings.For(input);
        var result = await ollama.GenerateAsync(input.Text, settings, cancellationToken);
        if (result.Trace is not { } trace) return new(null, result.ErrorCode);

        return new(new LanguageModelInferenceResponse(
            input,
            settings,
            InferenceModel.For(config.Model, result.Digest, config.EvaluatedModelDigest),
            trace.Text,
            trace.Steps,
            trace.Warnings,
            trace.StopReason,
            trace.ReportedStopReason,
            trace.TokenCount,
            trace.PromptTokenCount,
            trace.TotalSeconds,
            trace.LoadSeconds), null);
    }
}
