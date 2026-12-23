using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;

/// <summary>The vectors Ollama returned, one per text in the same order, or a stable error code.</summary>
public sealed record EmbeddingBatchResult(IReadOnlyList<float[]>? Embeddings, string? ErrorCode)
{
    public static EmbeddingBatchResult Failure(string errorCode) => new(null, errorCode);
}

/// <summary>The digest that identifies the exact model files, or a stable error code.</summary>
public sealed record ModelDigestResult(string? Digest, string? ErrorCode);

/// <summary>
/// This lab's own Ollama client, copied from LAB-004's (features do not import each other, see docs/architecture.md). It embeds stored
/// documents with EmbeddingGemma's document format and the learner's search text with its query format, and reads the
/// model digest, with no SDK and no AI framework.
/// </summary>
public sealed class HybridSearchOllamaClient(
    HttpClient httpClient,
    IOptions<HybridSearchOptions> options,
    ILogger<HybridSearchOllamaClient> logger)
{
    /// <summary>
    /// EmbeddingGemma's input format for documents that will be stored and searched (its model card's
    /// "Retrieval (Document)" prompt), with no title. Every stored passage gets exactly this profile.
    /// </summary>
    public const string DocumentProfile = "title: none | text: {content}";

    public const string DocumentPrefix = "title: none | text: ";

    /// <summary>
    /// EmbeddingGemma's input format for the text a search looks for (its model card's "Retrieval (Query)" prompt).
    /// The search text and the stored passages get different instructions, as the model card recommends for retrieval.
    /// </summary>
    public const string QueryProfile = "task: search result | query: {content}";

    public const string QueryPrefix = "task: search result | query: ";

    // With truncate = false, a text that does not fit is an error instead of being cut.
    private sealed record EmbedRequest(string Model, IReadOnlyList<string> Input, bool Truncate);

    private sealed record EmbedResponse(string? Model, float[][]? Embeddings);

    private sealed record ErrorResponse(string? Error);

    private sealed record TagsResponse(IReadOnlyList<TagsModel>? Models);

    private sealed record TagsModel(string? Name, string? Model, string? Digest);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Sends all texts in one POST /api/embed, each with the document prefix exactly once, and checks the answer. The
    /// background loading passes its own, longer time limit (<see cref="HybridSearchOptions.SeedTimeout"/>), since
    /// a large batch takes minutes on a CPU; otherwise <see cref="HybridSearchOptions.Timeout"/> applies.
    /// </summary>
    public Task<EmbeddingBatchResult> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken, TimeSpan? timeout = null) =>
        EmbedAsync(DocumentPrefix, texts, timeout, cancellationToken);

    /// <summary>Embeds the learner's search text, unchanged, with the query prefix exactly once.</summary>
    public Task<EmbeddingBatchResult> EmbedQueryAsync(string text, CancellationToken cancellationToken) =>
        EmbedAsync(QueryPrefix, [text], null, cancellationToken);

    private async Task<EmbeddingBatchResult> EmbedAsync(string prefix, IReadOnlyList<string> texts, TimeSpan? timeout, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var request = new EmbedRequest(settings.Model, [.. texts.Select(text => prefix + text)], Truncate: false);

        var (body, errorCode) = await SendAsync<EmbedResponse>(
            token => httpClient.PostAsJsonAsync("api/embed", request, token), cancellationToken, timeout);
        if (errorCode is not null) return EmbeddingBatchResult.Failure(errorCode);

        if (body?.Embeddings is not { } embeddings || body.Model != settings.Model || !AreValid(embeddings, texts.Count, settings.ExpectedDimensions))
        {
            logger.LogWarning(
                "Ollama returned {Count} embeddings from model {Model}; expected {Expected} from {ExpectedModel} with {Dimensions} finite, nonzero values",
                body?.Embeddings?.Length, body?.Model, texts.Count, settings.Model, settings.ExpectedDimensions);
            return EmbeddingBatchResult.Failure(HybridSearchErrorCodes.InvalidResponse);
        }

        return new EmbeddingBatchResult(embeddings, null);
    }

    /// <summary>
    /// Reads the digest of the configured model from Ollama's model list (GET /api/tags). The digest changes when the
    /// model files change, even if the tag stays the same, so vectors from different models are never mixed.
    /// </summary>
    public async Task<ModelDigestResult> GetModelDigestAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var (body, errorCode) = await SendAsync<TagsResponse>(token => httpClient.GetAsync("api/tags", token), cancellationToken);
        if (errorCode is not null) return new(null, errorCode);

        var model = body?.Models?.FirstOrDefault(item => item.Name == settings.Model || item.Model == settings.Model);
        if (model is null)
        {
            logger.LogWarning("Ollama does not have the model {Model}", settings.Model);
            return new(null, HybridSearchErrorCodes.ModelNotAvailable);
        }

        return string.IsNullOrWhiteSpace(model.Digest)
            ? new(null, HybridSearchErrorCodes.InvalidResponse)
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
        Func<CancellationToken, Task<HttpResponseMessage>> send, CancellationToken cancellationToken, TimeSpan? timeLimit = null)
    {
        var settings = options.Value;
        var limit = timeLimit ?? settings.Timeout;
        // The learner's request can be cancelled; the lab's own time limit gives a 504.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(limit);

        try
        {
            using var response = await send(timeout.Token);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                if (await IsMissingModelAsync(response, timeout.Token))
                {
                    logger.LogWarning("Ollama does not have the model {Model}", settings.Model);
                    return (default, HybridSearchErrorCodes.ModelNotAvailable);
                }

                logger.LogWarning("{BaseUrl} answered 404 without naming a missing model; check OllamaBaseUrl", settings.OllamaBaseUrl);
                return (default, HybridSearchErrorCodes.EmbeddingFailed);
            }

            if (!response.IsSuccessStatusCode)
            {
                // Ollama's error text may repeat part of the input, so only the status is logged.
                logger.LogWarning("Ollama answered {StatusCode}", (int)response.StatusCode);
                return (default, HybridSearchErrorCodes.EmbeddingFailed);
            }

            return (await ReadJsonAsync<T>(response.Content, timeout.Token), null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Ollama did not answer within {Timeout}", limit);
            return (default, HybridSearchErrorCodes.Timeout);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning("Ollama could not be reached at {BaseUrl}: {Error}", settings.OllamaBaseUrl, exception.HttpRequestError);
            return (default, HybridSearchErrorCodes.ServiceUnavailable);
        }
        catch (IOException exception)
        {
            logger.LogWarning("The connection to Ollama at {BaseUrl} ended early: {ExceptionType}", settings.OllamaBaseUrl, exception.GetType().Name);
            return (default, HybridSearchErrorCodes.ServiceUnavailable);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            logger.LogWarning("Ollama's answer could not be read");
            return (default, HybridSearchErrorCodes.InvalidResponse);
        }
    }

    /// <summary>True when the 404 body is one of Ollama's missing-model errors (for example "model '&lt;tag&gt;' not found").</summary>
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

    /// <summary>Reads a JSON body as UTF-8, which is what Ollama sends, whatever charset the Content-Type declares.</summary>
    private static async Task<T?> ReadJsonAsync<T>(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
    }
}
