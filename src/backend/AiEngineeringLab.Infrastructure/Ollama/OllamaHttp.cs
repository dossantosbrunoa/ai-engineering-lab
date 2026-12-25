using System.Text.Json;

namespace AiEngineeringLab.Infrastructure.Ollama;

/// <summary>What every request to Ollama has in common, with no SDK: its address and how its answers are read.</summary>
public static class OllamaHttp
{
    // The same settings as ReadFromJsonAsync (camelCase names).
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // Ollama's error body: { "error": "model '<tag>' not found" } when the model has not been downloaded.
    private sealed record ErrorResponse(string? Error);

    /// <summary>
    /// Prepares a typed client. Its own time limit is off: the lab applies one, so a timeout can be told from a request
    /// that the learner cancelled.
    /// </summary>
    public static void Configure(HttpClient httpClient, Uri address)
    {
        httpClient.BaseAddress = WithTrailingSlash(address);
        httpClient.Timeout = Timeout.InfiniteTimeSpan;
    }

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

    /// <summary>
    /// Reads a JSON body as UTF-8, which is what Ollama sends. Unlike ReadFromJsonAsync, it ignores the charset of the
    /// Content-Type, so an unknown charset gives a JsonException (an invalid answer) instead of an unexpected failure.
    /// </summary>
    public static async Task<T?> ReadJsonAsync<T>(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken);
    }

    /// <summary>
    /// True when the body of a 404 is one of Ollama's missing-model errors, such as <c>model '&lt;tag&gt;' not found</c>
    /// or <c>model "&lt;tag&gt;" not found, try pulling it first</c> (both in Ollama's server/routes.go). Its text is
    /// never logged.
    /// </summary>
    public static async Task<bool> IsMissingModelAsync(HttpResponseMessage response, CancellationToken cancellationToken)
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
}
