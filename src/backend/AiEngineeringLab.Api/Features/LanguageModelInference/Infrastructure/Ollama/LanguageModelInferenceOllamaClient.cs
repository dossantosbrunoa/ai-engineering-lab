using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiEngineeringLab.Api.Features.LanguageModelInference.Application.Interfaces;
using AiEngineeringLab.Api.Features.LanguageModelInference.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;
using Microsoft.Extensions.Options;
using static AiEngineeringLab.Api.Features.LanguageModelInference.Domain.LanguageModelInferenceErrorCodes;

namespace AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure.Ollama;

/// <summary>
/// The whole integration with Ollama for LAB-008: reads the installed model's digest (GET /api/tags) and sends one
/// generation request (POST /api/generate). No SDK and no AI framework, so the request is easy to read.
/// The time limit comes from the caller's token (one budget per run); a cancelled token is never turned into an error
/// code here, so the endpoint can tell the learner's cancellation from the lab's timeout.
/// </summary>
public sealed class LanguageModelInferenceOllamaClient(
    HttpClient httpClient,
    IOptions<LanguageModelInferenceOptions> options,
    ILogger<LanguageModelInferenceOllamaClient> logger) : ILanguageModelInferenceOllamaClient
{
    /// <summary>
    /// The address to use as an HttpClient base address. A trailing slash keeps any path of the configured address
    /// when "api/generate" is added to it.
    /// </summary>
    public static Uri WithTrailingSlash(Uri address)
    {
        if (address.AbsolutePath.EndsWith('/')) return address;
        return new UriBuilder(address) { Path = address.AbsolutePath + "/" }.Uri;
    }

    private sealed record TagsResponse(IReadOnlyList<TagsModel>? Models);

    private sealed record TagsModel(string? Name, string? Model, string? Digest);

    // Ollama's error body: { "error": "model '<tag>' not found" } when the model has not been downloaded.
    private sealed record ErrorResponse(string? Error);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// The exact request this lab sends: the text, unchanged, and the decoding settings chosen by
    /// <see cref="InferenceSettings.For"/>. Public so tests can check every value.
    /// </summary>
    public static OllamaGenerateRequest BuildRequest(string model, string text, InferenceSettings settings) =>
        new(
            model,
            text,
            Raw: true,
            Stream: false,
            Logprobs: true,
            TopLogprobs: settings.TopLogprobs,
            new OllamaGenerateOptions(
                settings.Temperature,
                settings.Seed,
                settings.MaxNewTokens,
                settings.TopK,
                settings.TopP,
                settings.MinP,
                settings.RepeatPenalty,
                settings.ContextLength));

    /// <summary>Generates a continuation of <paramref name="text"/> with these decoding settings.</summary>
    public async Task<OllamaGenerationResult> GenerateAsync(string text, InferenceSettings settings, CancellationToken cancellationToken)
    {
        var config = options.Value;
        try
        {
            // 1. The digest of the installed tag, so the page can say whether it is the evaluated model.
            using (var tags = await httpClient.GetAsync("api/tags", cancellationToken))
            {
                if (!tags.IsSuccessStatusCode)
                {
                    logger.LogWarning("Ollama answered {StatusCode} to the model list", (int)tags.StatusCode);
                    return OllamaGenerationResult.Failure(InferenceFailed);
                }

                var list = await ReadJsonAsync<TagsResponse>(tags.Content, cancellationToken);
                if (list?.Models is null) return OllamaGenerationResult.Failure(InvalidResponse);

                var model = list.Models.FirstOrDefault(item => item.Name == config.Model || item.Model == config.Model);
                if (model is null)
                {
                    logger.LogWarning("Ollama does not have the model {Model}", config.Model);
                    return OllamaGenerationResult.Failure(ModelNotAvailable);
                }

                var digest = string.IsNullOrWhiteSpace(model.Digest) ? null : model.Digest;

                // 2. The generation itself, in one non-streamed request.
                using var response = await httpClient.PostAsJsonAsync("api/generate", BuildRequest(config.Model, text, settings), cancellationToken);

                if (response.StatusCode == HttpStatusCode.NotFound && await IsMissingModelAsync(response, cancellationToken))
                {
                    // Removed between the two requests.
                    logger.LogWarning("Ollama does not have the model {Model}", config.Model);
                    return OllamaGenerationResult.Failure(ModelNotAvailable);
                }

                if (!response.IsSuccessStatusCode)
                {
                    // Ollama's error text may repeat part of the input, so only the status is logged.
                    logger.LogWarning("Ollama answered {StatusCode} to the generation request", (int)response.StatusCode);
                    return OllamaGenerationResult.Failure(InferenceFailed);
                }

                var body = await ReadJsonAsync<OllamaGenerateResponse>(response.Content, cancellationToken);
                if (body is null) return OllamaGenerationResult.Failure(InvalidResponse);
                var result = ToResult(digest, body);
                if (result.ErrorCode is not null) logger.LogWarning("Ollama's generation answer is missing required fields or has an impossible log probability");
                return result;
            }
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            // The learner cancelled or the budget ran out: the endpoint decides which one.
            throw new OperationCanceledException(cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("Ollama could not be reached at {BaseUrl}: {Error}", config.OllamaBaseUrl, exception.HttpRequestError);
            return OllamaGenerationResult.Failure(ServiceUnavailable);
        }
        catch (IOException exception)
        {
            // The connection ended while the answer was being read (HttpIOException derives from IOException).
            logger.LogWarning("The connection to Ollama at {BaseUrl} ended early: {ExceptionType}", config.OllamaBaseUrl, exception.GetType().Name);
            return OllamaGenerationResult.Failure(ServiceUnavailable);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            logger.LogWarning("Ollama's answer could not be read");
            return OllamaGenerationResult.Failure(InvalidResponse);
        }
    }

    /// <summary>
    /// Checks Ollama's answer and turns it into the lab's trace (<see cref="InferenceStep.From"/> calculates each step).
    /// An answer without what every one must have (a finished generation with text and, for each token, a piece and a
    /// log probability that gives a finite probability) is INVALID_INFERENCE_RESPONSE. A finite probability above 1 is
    /// kept as reported, and the step gets a warning.
    /// Public so tests can check every field.
    /// </summary>
    public static OllamaGenerationResult ToResult(string? digest, OllamaGenerateResponse answer)
    {
        if (answer.Done is not true || answer.Response is null) return OllamaGenerationResult.Failure(InvalidResponse);

        var steps = new List<InferenceStep>();
        foreach (var entry in answer.Logprobs ?? [])
        {
            var candidates = new List<ReportedToken>();
            foreach (var item in entry.TopLogprobs ?? [])
            {
                if (item.Token is null || item.Logprob is not { } candidateLogprob) return OllamaGenerationResult.Failure(InvalidResponse);
                var candidate = new ReportedToken(item.Token, item.Bytes, candidateLogprob);
                if (!HasFiniteNumbers(candidate)) return OllamaGenerationResult.Failure(InvalidResponse);
                candidates.Add(candidate);
            }

            if (entry.Token is null || entry.Logprob is not { } logprob) return OllamaGenerationResult.Failure(InvalidResponse);
            var chosen = new ReportedToken(entry.Token, entry.Bytes, logprob);
            if (!HasFiniteNumbers(chosen)) return OllamaGenerationResult.Failure(InvalidResponse);
            steps.Add(InferenceStep.From(steps.Count, chosen, candidates));
        }

        return new OllamaGenerationResult(null, digest, new InferenceTrace(
            answer.Response, steps, answer.DoneReason, answer.EvalCount, answer.PromptEvalCount,
            ToSeconds(answer.TotalDuration), ToSeconds(answer.LoadDuration)));
    }

    /// <summary>False when the numbers are too large to be a probability at all; JSON cannot carry an infinite value.</summary>
    private static bool HasFiniteNumbers(ReportedToken token) =>
        double.IsFinite(token.LogProbability) && double.IsFinite(token.Probability);

    /// <summary>Ollama reports durations in nanoseconds.</summary>
    private static double? ToSeconds(long? nanoseconds) => nanoseconds is { } value ? value / 1e9 : null;

    /// <summary>True when a 404 body is one of Ollama's missing-model errors. Its text is never logged.</summary>
    private static async Task<bool> IsMissingModelAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var body = await ReadJsonAsync<ErrorResponse>(response.Content, cancellationToken);
            return body?.Error is { } error &&
                error.StartsWith("model ", StringComparison.OrdinalIgnoreCase) &&
                error.Contains(" not found", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Reads a JSON body as UTF-8, which is what Ollama sends, whatever the charset of the Content-Type.</summary>
    private static async Task<T?> ReadJsonAsync<T>(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
    }
}
