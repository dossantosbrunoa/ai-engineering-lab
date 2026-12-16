using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using static AiEngineeringLab.Api.Features.LanguageModelInference.LanguageModelInferenceErrorCodes;

namespace AiEngineeringLab.Api.Features.LanguageModelInference;

// Ollama's own JSON (snake_case), as documented for POST /api/generate and observed on Ollama 0.40.19.

/// <summary>The decoding options sent with every run. Only temperature, seed and num_predict come from the learner.</summary>
public sealed record OllamaGenerateOptions(
    [property: JsonPropertyName("temperature")] double Temperature,
    [property: JsonPropertyName("seed")] long Seed,
    [property: JsonPropertyName("num_predict")] int NumPredict,
    [property: JsonPropertyName("top_k")] int TopK,
    [property: JsonPropertyName("top_p")] double TopP,
    [property: JsonPropertyName("min_p")] double MinP,
    [property: JsonPropertyName("repeat_penalty")] double RepeatPenalty,
    [property: JsonPropertyName("num_ctx")] int NumCtx);

/// <summary>
/// The whole generation request. <c>raw</c> sends the text exactly, with no chat template; <c>think</c> and
/// <c>stop</c> are never sent (LAB-008 "Inputs and parameters").
/// </summary>
public sealed record OllamaGenerateRequest(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("prompt")] string Prompt,
    [property: JsonPropertyName("raw")] bool Raw,
    [property: JsonPropertyName("stream")] bool Stream,
    [property: JsonPropertyName("logprobs")] bool Logprobs,
    [property: JsonPropertyName("top_logprobs")] int TopLogprobs,
    [property: JsonPropertyName("options")] OllamaGenerateOptions Options);

public sealed record OllamaTokenLogprob(
    [property: JsonPropertyName("token")] string? Token,
    [property: JsonPropertyName("logprob")] double? Logprob,
    [property: JsonPropertyName("bytes")] int[]? Bytes,
    [property: JsonPropertyName("top_logprobs")] OllamaTokenLogprob[]? TopLogprobs);

public sealed record OllamaGenerateResponse(
    [property: JsonPropertyName("model")] string? Model,
    [property: JsonPropertyName("response")] string? Response,
    [property: JsonPropertyName("done")] bool? Done,
    [property: JsonPropertyName("done_reason")] string? DoneReason,
    [property: JsonPropertyName("eval_count")] int? EvalCount,
    [property: JsonPropertyName("prompt_eval_count")] int? PromptEvalCount,
    [property: JsonPropertyName("total_duration")] long? TotalDuration,
    [property: JsonPropertyName("load_duration")] long? LoadDuration,
    [property: JsonPropertyName("logprobs")] OllamaTokenLogprob[]? Logprobs);

/// <summary>The installed digest and Ollama's answer, or a stable error code.</summary>
public sealed record OllamaGenerationResult(string? Digest, OllamaGenerateResponse? Response, string? ErrorCode)
{
    public static OllamaGenerationResult Failure(string errorCode) => new(null, null, errorCode);
}

/// <summary>
/// The whole integration with Ollama for LAB-008: reads the installed model's digest (GET /api/tags) and sends one
/// generation request (POST /api/generate). No SDK and no AI framework, so the request is easy to read.
/// The time limit comes from the caller's token (one budget per run); a cancelled token is never turned into an error
/// code here, so the endpoint can tell the learner's cancellation from the lab's timeout.
/// </summary>
public sealed class LanguageModelInferenceOllamaClient(
    HttpClient httpClient,
    IOptions<LanguageModelInferenceOptions> options,
    ILogger<LanguageModelInferenceOllamaClient> logger)
{
    private sealed record TagsResponse(IReadOnlyList<TagsModel>? Models);

    private sealed record TagsModel(string? Name, string? Model, string? Digest);

    // Ollama's error body: { "error": "model '<tag>' not found" } when the model has not been downloaded.
    private sealed record ErrorResponse(string? Error);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>The exact request this lab sends for a validated input. Public so tests can check every value.</summary>
    public static OllamaGenerateRequest BuildRequest(string model, InferenceInput input)
    {
        var settings = EffectiveSettings(input);
        return new OllamaGenerateRequest(
            model,
            input.Text,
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
    }

    /// <summary>Greedy selection is temperature 0 (the sampler then keeps only the top token) with a fixed seed.</summary>
    public static InferenceSettings EffectiveSettings(InferenceInput input) => new(
        input.Selection == InferenceSelections.Sampling ? input.Temperature!.Value : 0,
        input.Selection == InferenceSelections.Sampling ? input.Seed!.Value : InferenceLimits.GreedySeed,
        input.MaxNewTokens,
        InferenceLimits.TopLogprobs,
        InferenceLimits.TopK,
        InferenceLimits.TopP,
        InferenceLimits.MinP,
        InferenceLimits.RepeatPenalty,
        InferenceLimits.ContextLength);

    public async Task<OllamaGenerationResult> GenerateAsync(InferenceInput input, CancellationToken cancellationToken)
    {
        var settings = options.Value;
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

                var model = list.Models.FirstOrDefault(item => item.Name == settings.Model || item.Model == settings.Model);
                if (model is null)
                {
                    logger.LogWarning("Ollama does not have the model {Model}", settings.Model);
                    return OllamaGenerationResult.Failure(ModelNotAvailable);
                }

                var digest = string.IsNullOrWhiteSpace(model.Digest) ? null : model.Digest;

                // 2. The generation itself, in one non-streamed request.
                using var response = await httpClient.PostAsJsonAsync("api/generate", BuildRequest(settings.Model, input), cancellationToken);

                if (response.StatusCode == HttpStatusCode.NotFound && await IsMissingModelAsync(response, cancellationToken))
                {
                    // Removed between the two requests.
                    logger.LogWarning("Ollama does not have the model {Model}", settings.Model);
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
                return new OllamaGenerationResult(digest, body, null);
            }
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            // The learner cancelled or the budget ran out: the endpoint decides which one.
            throw new OperationCanceledException(cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("Ollama could not be reached at {BaseUrl}: {Error}", settings.OllamaBaseUrl, exception.HttpRequestError);
            return OllamaGenerationResult.Failure(ServiceUnavailable);
        }
        catch (IOException exception)
        {
            // The connection ended while the answer was being read (HttpIOException derives from IOException).
            logger.LogWarning("The connection to Ollama at {BaseUrl} ended early: {ExceptionType}", settings.OllamaBaseUrl, exception.GetType().Name);
            return OllamaGenerationResult.Failure(ServiceUnavailable);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            logger.LogWarning("Ollama's answer could not be read");
            return OllamaGenerationResult.Failure(InvalidResponse);
        }
    }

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
