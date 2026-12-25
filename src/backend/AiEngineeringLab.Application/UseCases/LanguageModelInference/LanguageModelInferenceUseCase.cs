using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Domain.LanguageModelInference;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Application.UseCases.LanguageModelInference;

/// <summary>
/// One run: decides the decoding settings, asks Ollama for the continuation and checks whether the installed model is
/// the evaluated one. The caller holds the <see cref="LanguageModelInferenceGate"/>, and its token carries the time budget and
/// the learner's cancellation.
/// </summary>
public sealed class LanguageModelInferenceUseCase(
    ILanguageModelInferenceOllamaClient ollama,
    IOptions<LanguageModelInferenceSettings> options)
{
    /// <summary>Expects an input from <see cref="LanguageModelInferenceValidator"/>.</summary>
    public async Task<Outcome<LanguageModelInferenceResult>> RunAsync(InferenceInput input, CancellationToken cancellationToken)
    {
        var config = options.Value;
        var settings = InferenceSettings.For(input);
        var result = await ollama.GenerateAsync(input.Text, settings, cancellationToken);
        if (result.Trace is not { } trace) return Outcome<LanguageModelInferenceResult>.Failure(result.ErrorCode!);

        var model = InferenceModel.For(config.Model, result.Digest, config.EvaluatedModelDigest);
        return Outcome<LanguageModelInferenceResult>.Success(new LanguageModelInferenceResult(input, settings, model, trace));
    }
}
