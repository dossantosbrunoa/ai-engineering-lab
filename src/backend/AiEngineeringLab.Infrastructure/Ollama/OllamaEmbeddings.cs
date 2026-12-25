using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiEngineeringLab.Application.Embeddings;
using AiEngineeringLab.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;

namespace AiEngineeringLab.Infrastructure.Ollama;

/// <summary>
/// The requests for embeddings that the clients of the labs share: one POST /api/embed with all the texts, with the
/// checks of the answer, and the digest of the model. There is no SDK and no AI framework, so the request is easy to read. Each lab's client has its
/// own settings and decides the instruction that goes before each text.
/// </summary>
public sealed class OllamaEmbeddings(HttpClient httpClient, OllamaEmbeddingOptions settings, ILogger logger)
{
    // Ollama's request body. With truncate = false, a text that does not fit is an error instead of being cut.
    private sealed record EmbedRequest(string Model, IReadOnlyList<string> Input, bool Truncate);

    private sealed record EmbedResponse(string? Model, float[][]? Embeddings);

    /// <summary>
    /// Sends each text with <paramref name="prefix"/> exactly once. The caller's cancellation surfaces as an exception;
    /// the time limit gives <see cref="EmbeddingErrorCodes.Timeout"/>.
    /// </summary>
    public async Task<EmbeddingBatchResult> EmbedAsync(string prefix, IReadOnlyList<string> texts, TimeSpan timeLimit, CancellationToken cancellationToken)
    {
        var request = new EmbedRequest(settings.Model, [.. texts.Select(text => prefix + text)], Truncate: false);
        var (body, errorCode) = await SendAsync<EmbedResponse>(
            token => httpClient.PostAsJsonAsync("api/embed", request, token), timeLimit, cancellationToken);
        if (errorCode is not null) return EmbeddingBatchResult.Failure(errorCode);

        if (body?.Embeddings is not { } embeddings || body.Model != settings.Model || !AreValid(embeddings, texts.Count, settings.ExpectedDimensions))
        {
            logger.LogWarning(
                "Ollama returned {Count} embeddings from model {Model}; expected {Expected} from {ExpectedModel} with {Dimensions} finite, nonzero values",
                body?.Embeddings?.Length, body?.Model, texts.Count, settings.Model, settings.ExpectedDimensions);
            return EmbeddingBatchResult.Failure(EmbeddingErrorCodes.InvalidResponse);
        }

        return EmbeddingBatchResult.Success(embeddings);
    }

    /// <summary>
    /// Reads the digest of the configured model from Ollama's model list (GET /api/tags). The digest changes when the
    /// model files change, even if the tag stays the same, so vectors from different models are never mixed.
    /// </summary>
    public async Task<ModelDigestResult> GetModelDigestAsync(CancellationToken cancellationToken)
    {
        var (body, errorCode) = await SendAsync<OllamaTags>(token => httpClient.GetAsync("api/tags", token), settings.Timeout, cancellationToken);
        if (errorCode is not null) return new(null, errorCode);

        if (body?.Find(settings.Model) is not { } model)
        {
            logger.LogWarning("Ollama does not have the model {Model}", settings.Model);
            return new(null, EmbeddingErrorCodes.ModelNotAvailable);
        }

        return string.IsNullOrWhiteSpace(model.Digest)
            ? new(null, EmbeddingErrorCodes.InvalidResponse)
            : new(model.Digest, null);
    }

    /// <summary>Exactly one vector per text, each with the expected size, finite values and some direction.</summary>
    public static bool AreValid(IReadOnlyList<float[]?> embeddings, int expectedCount, int expectedDimensions) =>
        embeddings.Count == expectedCount &&
        embeddings.All(vector =>
            vector is not null &&
            vector.Length == expectedDimensions &&
            vector.All(float.IsFinite) &&
            vector.Any(value => value != 0));

    private async Task<(T? Body, string? ErrorCode)> SendAsync<T>(
        Func<CancellationToken, Task<HttpResponseMessage>> send, TimeSpan timeLimit, CancellationToken cancellationToken)
    {
        // The learner's request can be cancelled (page closed, Clear); the lab's own time limit gives a 504.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(timeLimit);

        try
        {
            using var response = await send(timeout.Token);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                if (await OllamaHttp.IsMissingModelAsync(response, timeout.Token))
                {
                    logger.LogWarning("Ollama does not have the model {Model}", settings.Model);
                    return (default, EmbeddingErrorCodes.ModelNotAvailable);
                }

                // Another 404 (a wrong address or another service on the port) is not a missing model.
                logger.LogWarning("{BaseUrl} answered 404 without naming a missing model; check OllamaBaseUrl", settings.OllamaBaseUrl);
                return (default, EmbeddingErrorCodes.Failed);
            }

            if (!response.IsSuccessStatusCode)
            {
                // Ollama's error text may repeat part of the input, so only the status is logged.
                logger.LogWarning("Ollama answered {StatusCode}", (int)response.StatusCode);
                return (default, EmbeddingErrorCodes.Failed);
            }

            return (await OllamaHttp.ReadJsonAsync<T>(response.Content, timeout.Token), null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Ollama did not answer within {Timeout}", timeLimit);
            return (default, EmbeddingErrorCodes.Timeout);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("Ollama could not be reached at {BaseUrl}: {Error}", settings.OllamaBaseUrl, exception.HttpRequestError);
            return (default, EmbeddingErrorCodes.ServiceUnavailable);
        }
        catch (IOException exception)
        {
            // The connection ended while the answer was being read (HttpIOException derives from IOException).
            logger.LogWarning("The connection to Ollama at {BaseUrl} ended early: {ExceptionType}", settings.OllamaBaseUrl, exception.GetType().Name);
            return (default, EmbeddingErrorCodes.ServiceUnavailable);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            logger.LogWarning("Ollama's answer could not be read");
            return (default, EmbeddingErrorCodes.InvalidResponse);
        }
    }
}
