using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiEngineeringLab.Api.Features.TextEmbeddings.Application.Interfaces;
using AiEngineeringLab.Api.Features.TextEmbeddings.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.TextEmbeddings.Domain;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure.Ollama;

/// <summary>
/// Asks a local Ollama for the embeddings of two texts with one POST /api/embed request, and checks the answer.
/// This class is the whole integration: no SDK and no AI framework, so the request is easy to read.
/// </summary>
public sealed class TextEmbeddingsOllamaClient(
    HttpClient httpClient,
    IOptions<TextEmbeddingsOptions> options,
    ILogger<TextEmbeddingsOllamaClient> logger) : ITextEmbeddingsOllamaClient
{
    /// <summary>
    /// The address to use as an HttpClient base address. A trailing slash keeps any path of the configured
    /// address when "api/embed" is added to it.
    /// </summary>
    public static Uri WithTrailingSlash(Uri address)
    {
        // Only the path changes: it stays escaped (%2F is not turned into /), and a query keeps its place.
        if (address.AbsolutePath.EndsWith('/')) return address;
        return new UriBuilder(address) { Path = address.AbsolutePath + "/" }.Uri;
    }

    // Ollama's request body. With truncate = false, a text that does not fit is an error instead of being cut.
    private sealed record EmbedRequest(string Model, IReadOnlyList<string> Input, bool Truncate);

    private sealed record EmbedResponse(string? Model, float[][]? Embeddings);

    // Ollama's error body: { "error": "model '<tag>' not found" } when the model has not been downloaded.
    private sealed record ErrorResponse(string? Error);

    // The same settings as ReadFromJsonAsync (camelCase names).
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<OllamaEmbeddingResult> EmbedAsync(string textA, string textB, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var request = new EmbedRequest(settings.Model, [EmbeddingFormats.SimilarityPrefix + textA, EmbeddingFormats.SimilarityPrefix + textB], Truncate: false);

        // The learner's request can be cancelled (page closed, Clear); the lab's own time limit gives a 504.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(settings.Timeout);

        try
        {
            using var response = await httpClient.PostAsJsonAsync("api/embed", request, timeout.Token);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                if (await IsMissingModelAsync(response, timeout.Token))
                {
                    logger.LogWarning("Ollama does not have the model {Model}", settings.Model);
                    return OllamaEmbeddingResult.Failure(TextEmbeddingsErrorCodes.ModelNotAvailable);
                }

                // Another 404 (a wrong address or another service on the port) is not a missing model.
                logger.LogWarning("{BaseUrl} answered 404 without naming a missing model; check OllamaBaseUrl", settings.OllamaBaseUrl);
                return OllamaEmbeddingResult.Failure(TextEmbeddingsErrorCodes.Failed);
            }

            if (!response.IsSuccessStatusCode)
            {
                // Ollama's error text may repeat part of the input, so only the status is logged.
                logger.LogWarning("Ollama answered {StatusCode}", (int)response.StatusCode);
                return OllamaEmbeddingResult.Failure(TextEmbeddingsErrorCodes.Failed);
            }

            var body = await ReadJsonAsync<EmbedResponse>(response.Content, timeout.Token);
            if (body is null || !IsValid(body, settings))
            {
                logger.LogWarning(
                    "Ollama returned {Count} embeddings from model {Model}; expected 2 from {ExpectedModel} with {Dimensions} finite, nonzero values",
                    body?.Embeddings?.Length, body?.Model, settings.Model, settings.ExpectedDimensions);
                return OllamaEmbeddingResult.Failure(TextEmbeddingsErrorCodes.InvalidResponse);
            }

            return new OllamaEmbeddingResult(body.Model, body.Embeddings, null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Ollama did not answer within {Timeout}", settings.Timeout);
            return OllamaEmbeddingResult.Failure(TextEmbeddingsErrorCodes.Timeout);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("Ollama could not be reached at {BaseUrl}: {Error}", settings.OllamaBaseUrl, exception.HttpRequestError);
            return OllamaEmbeddingResult.Failure(TextEmbeddingsErrorCodes.ServiceUnavailable);
        }
        catch (IOException exception)
        {
            // The connection ended while the answer was being read (HttpIOException derives from IOException).
            logger.LogWarning("The connection to Ollama at {BaseUrl} ended early: {ExceptionType}", settings.OllamaBaseUrl, exception.GetType().Name);
            return OllamaEmbeddingResult.Failure(TextEmbeddingsErrorCodes.ServiceUnavailable);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            logger.LogWarning("Ollama's answer could not be read as embeddings");
            return OllamaEmbeddingResult.Failure(TextEmbeddingsErrorCodes.InvalidResponse);
        }
    }

    /// <summary>Exactly two vectors from the configured model, with the expected size, finite values and some direction.</summary>
    private static bool IsValid(EmbedResponse body, TextEmbeddingsOptions settings) =>
        body.Model == settings.Model &&
        body.Embeddings is { Length: 2 } embeddings &&
        embeddings.All(vector =>
            vector is not null &&
            vector.Length == settings.ExpectedDimensions &&
            vector.All(float.IsFinite) &&
            vector.Any(value => value != 0));

    /// <summary>
    /// True when the 404 body is one of Ollama's missing-model errors, such as <c>model '&lt;tag&gt;' not found</c> or
    /// <c>model "&lt;tag&gt;" not found, try pulling it first</c> (both in Ollama's server/routes.go). Its text is
    /// never logged.
    /// </summary>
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

    /// <summary>
    /// Reads a JSON body as UTF-8, which is what Ollama sends. Unlike ReadFromJsonAsync, it ignores the charset of the
    /// Content-Type, so an unknown charset gives a JsonException (an invalid answer) instead of an unexpected failure.
    /// </summary>
    private static async Task<T?> ReadJsonAsync<T>(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
    }
}
