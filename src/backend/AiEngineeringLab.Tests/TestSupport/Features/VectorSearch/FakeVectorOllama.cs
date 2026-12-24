using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

/// <summary>
/// A test double that plays Ollama's role for LAB-004: /api/tags and /api/embed. Every value it returns is invented for
/// the test; these tests never run a model and say nothing about real embeddings.
/// </summary>
public sealed class FakeVectorOllama(Func<string, JsonElement?, HttpResponseMessage>? answer = null) : HttpMessageHandler
{
    public const string Model = "embeddinggemma:300m-qat-q4_0";
    public const string Digest = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    public List<(string Path, JsonElement? Body)> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        JsonElement? body = null;
        if (request.Content is not null)
        {
            using var document = JsonDocument.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
            body = document.RootElement.Clone();
        }

        var path = request.RequestUri!.AbsolutePath;
        Requests.Add((path, body));
        return (answer ?? Default)(path, body);
    }

    public static HttpResponseMessage Json(object value, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = JsonContent.Create(value) };

    /// <summary>The model list with the configured model, and one deterministic vector per input text.</summary>
    public static HttpResponseMessage Default(string path, JsonElement? body) => path switch
    {
        "/api/tags" => Json(new { models = new[] { new { name = Model, model = Model, digest = Digest } } }),
        "/api/embed" => Json(new
        {
            model = Model,
            embeddings = body!.Value.GetProperty("input").EnumerateArray().Select(input => VectorFor(input.GetString()!)).ToArray(),
        }),
        _ => new HttpResponseMessage(HttpStatusCode.NotFound),
    };

    /// <summary>A 768-value vector computed from the text, so the same text always gets the same invented vector.</summary>
    public static float[] VectorFor(string text)
    {
        // string.GetHashCode is randomized per process; a seed computed from the characters keeps tests repeatable.
        var random = new Random(text.Aggregate(17, (hash, character) => unchecked(hash * 31 + character)));
        return [.. Enumerable.Range(0, 768).Select(_ => (float)(random.NextDouble() * 2 - 1))];
    }
}
