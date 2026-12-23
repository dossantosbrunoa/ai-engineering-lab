using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure;
using AiEngineeringLab.Api.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using static AiEngineeringLab.Api.Features.LanguageModelInference.LanguageModelInferenceErrorCodes;

namespace AiEngineeringLab.Api.Features.LanguageModelInference;

/// <summary>
/// LAB-008 endpoint (ADR-012). Ollama is not contacted at start-up, so the API and the other labs work without it.
/// One run at a time, with one time budget that covers the model list, model loading and generation.
/// </summary>
public static class LanguageModelInferenceEndpoints
{
    private const string Route = "/api/labs/language-model-inference/run";
    private const string InvalidRequestTitle = "Invalid language model inference request";

    public static IServiceCollection AddLanguageModelInference(this IServiceCollection services, IConfiguration configuration)
    {
        // A missing model tag or a zero timeout would fail every request without the lab's own error code, so the API
        // refuses to start with them instead.
        services.AddOptions<LanguageModelInferenceOptions>()
            .Bind(configuration.GetSection(LanguageModelInferenceOptions.SectionName))
            .Validate(options => options.OllamaBaseUrl is { IsAbsoluteUri: true }, "LanguageModelInference:OllamaBaseUrl must be an absolute address.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Model), "LanguageModelInference:Model is required.")
            .Validate(options => options.Timeout > TimeSpan.Zero, "LanguageModelInference:Timeout must be greater than zero.")
            .ValidateOnStart();
        services.AddHttpClient<LanguageModelInferenceOllamaClient>((provider, httpClient) =>
        {
            httpClient.BaseAddress = LanguageModelInferenceOptions.WithTrailingSlash(
                provider.GetRequiredService<IOptions<LanguageModelInferenceOptions>>().Value.OllamaBaseUrl);
            // The endpoint applies the lab's own time limit, so it can tell a timeout from a cancelled request.
            httpClient.Timeout = System.Threading.Timeout.InfiniteTimeSpan;
        });
        services.AddSingleton<OperationGate>();
        // The budget's clock; tests replace it with a fake one so the timeout does not depend on machine speed.
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }

    public static IEndpointRouteBuilder MapLanguageModelInferenceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(Route, RunAsync).WithName("RunLanguageModelInference");
        return endpoints;
    }

    private static async Task<IResult> RunAsync(
        HttpRequest httpRequest,
        IOptions<JsonOptions> jsonOptions,
        IOptions<LanguageModelInferenceOptions> options,
        LanguageModelInferenceOllamaClient ollama,
        OperationGate gate,
        TimeProvider timeProvider,
        ILoggerFactory loggerFactory,
        CancellationToken requestAborted)
    {
        var (request, problem) = await LabRequestReader.ReadAsync<LanguageModelInferenceRequest>(
            httpRequest, jsonOptions, InferenceLimits.MaxRequestBodyBytes, InvalidRequestTitle, requestAborted);
        if (request is null) return problem!;

        var (input, errors) = LanguageModelInferenceValidator.Validate(request);
        if (input is null) return LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, errors);

        using var lease = gate.TryEnter();
        if (lease is null) return LabProblems.Conflict("Another generation is running", new LabError(OperationBusy));

        var settings = options.Value;
        var logger = loggerFactory.CreateLogger(typeof(LanguageModelInferenceEndpoints));

        // One budget for the whole run, linked with the learner's cancellation (page closed, Cancel).
        using var timeout = new CancellationTokenSource(settings.Timeout, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(requestAborted, timeout.Token);
        var seconds = (int)settings.Timeout.TotalSeconds;
        try
        {
            var effective = InferenceSettingsPolicy.Effective(input);
            var result = await ollama.GenerateAsync(input.Text, effective, linked.Token);
            if (result.ErrorCode is { } code) return Problem(code, settings.Model, seconds);

            var evaluated = LanguageModelInferenceOptions.NormalizeDigest(settings.EvaluatedModelDigest);
            var validated = result.Digest is { } digest && evaluated.Length > 0 &&
                LanguageModelInferenceOptions.NormalizeDigest(digest) == evaluated;
            // The configuration can leave the evaluated digest empty or null: the model is then reported as not validated.
            var model = new InferenceModel(settings.Model, result.Digest, settings.EvaluatedModelDigest ?? string.Empty, validated);

            var response = InferenceTraceMapper.Map(input, effective, model, result.Response!);
            if (response is null)
            {
                logger.LogWarning("Ollama's generation answer is missing required fields");
                return Problem(InvalidResponse, settings.Model, seconds);
            }

            return TypedResults.Ok(response);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !requestAborted.IsCancellationRequested)
        {
            logger.LogWarning("Generation stopped after the {Seconds} s budget", seconds);
            return Problem(LanguageModelInferenceErrorCodes.Timeout, settings.Model, seconds);
        }
        catch (OperationCanceledException) when (requestAborted.IsCancellationRequested)
        {
            // Nobody is waiting for an answer; cancelling the HTTP call also stops the generation in Ollama.
            logger.LogInformation("Language model inference request cancelled by the client");
            return Results.Empty;
        }
        catch (Exception exception)
        {
            // Log only the kind of failure: an exception message could repeat part of the learner's text.
            logger.LogError("Language model inference failed with {ExceptionType}", exception.GetType().FullName);
            return LabProblems.ServerError("Language model inference failed", new LabError(Failed));
        }
    }

    /// <summary>The status and title of each upstream code. Titles are for developers; the page translates the code.</summary>
    private static IResult Problem(string code, string model, int seconds) => code switch
    {
        ServiceUnavailable => LabProblems.Upstream(
            StatusCodes.Status503ServiceUnavailable, "Ollama is not reachable", new LabError(code)),
        ModelNotAvailable => LabProblems.Upstream(
            StatusCodes.Status503ServiceUnavailable, "The language model is not available",
            new LabError(code, Parameters: new Dictionary<string, object> { ["model"] = model })),
        LanguageModelInferenceErrorCodes.Timeout => LabProblems.Upstream(
            StatusCodes.Status504GatewayTimeout, "Ollama did not finish in time",
            new LabError(code, Parameters: new Dictionary<string, object> { ["seconds"] = seconds })),
        InvalidResponse => LabProblems.Upstream(
            StatusCodes.Status502BadGateway, "Ollama returned an unexpected answer", new LabError(code)),
        _ => LabProblems.Upstream(
            StatusCodes.Status502BadGateway, "Ollama could not generate the continuation", new LabError(InferenceFailed)),
    };
}
