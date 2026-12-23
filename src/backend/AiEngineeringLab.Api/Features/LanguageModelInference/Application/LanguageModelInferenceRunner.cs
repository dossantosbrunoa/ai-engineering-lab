using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;
using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;
using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure;
using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure.Ollama;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.LanguageModelInference.Application;

/// <summary>The response, or the stable error code to send back.</summary>
public sealed record LanguageModelInferenceOutcome(LanguageModelInferenceResponse? Response, string? ErrorCode);

/// <summary>
/// One run: decides the decoding settings, asks Ollama for the continuation, checks whether the installed model is the
/// evaluated one and maps the answer to the trace. The caller holds the lab's <see cref="OperationGate"/>, and its token
/// carries the time budget and the learner's cancellation.
/// </summary>
public sealed class LanguageModelInferenceRunner(
    LanguageModelInferenceOllamaClient ollama,
    IOptions<LanguageModelInferenceOptions> options,
    ILogger<LanguageModelInferenceRunner> logger)
{
    /// <summary>Expects an input from <see cref="LanguageModelInferenceValidator"/>.</summary>
    public async Task<LanguageModelInferenceOutcome> RunAsync(InferenceInput input, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var effective = InferenceSettingsPolicy.Effective(input);
        var result = await ollama.GenerateAsync(input.Text, effective, cancellationToken);
        if (result.ErrorCode is { } code) return new(null, code);

        var evaluated = ModelDigest.Normalize(settings.EvaluatedModelDigest);
        var validated = result.Digest is { } digest && evaluated.Length > 0 &&
            ModelDigest.Normalize(digest) == evaluated;
        // The configuration can leave the evaluated digest empty or null: the model is then reported as not validated.
        var model = new InferenceModel(settings.Model, result.Digest, settings.EvaluatedModelDigest ?? string.Empty, validated);

        var response = InferenceTraceMapper.Map(input, effective, model, result.Response!);
        if (response is null)
        {
            logger.LogWarning("Ollama's generation answer is missing required fields");
            return new(null, LanguageModelInferenceErrorCodes.InvalidResponse);
        }

        return new(response, null);
    }
}
