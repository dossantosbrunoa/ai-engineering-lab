using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>
/// A test double that plays Ollama's role for LAB-005: /api/tags and /api/embed. Its vectors are invented from the text:
/// these tests never run a model and say nothing about real embeddings.
/// </summary>
public sealed class FakeHybridOllama : HttpMessageHandler
{
    public const string Model = "embeddinggemma:300m-qat-q4_0";
    public const string Digest = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    public List<(string Path, JsonElement? Body)> Requests { get; } = [];

    /// <summary>Awaited before each /api/embed answer with the call's number (from 1); lets a test hold a loading.</summary>
    public Func<int, CancellationToken, Task>? BeforeEmbed { get; init; }

    /// <summary>The digest /api/tags reports; a test changes it to play a model that was pulled again.</summary>
    public string CurrentDigest { get; set; } = Digest;

    private int embedCalls;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri!.AbsolutePath == "/api/embed" && BeforeEmbed is { } wait) await wait(Interlocked.Increment(ref embedCalls), cancellationToken);

        JsonElement? body = null;
        if (request.Content is not null)
        {
            using var document = JsonDocument.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
            body = document.RootElement.Clone();
        }

        var path = request.RequestUri!.AbsolutePath;
        Requests.Add((path, body));
        return path switch
        {
            "/api/tags" => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { models = new[] { new { name = Model, model = Model, digest = CurrentDigest } } }),
            },
            "/api/embed" => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    model = Model,
                    embeddings = body!.Value.GetProperty("input").EnumerateArray().Select(input => VectorFor(input.GetString()!)).ToArray(),
                }),
            },
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    /// <summary>A 768-value vector computed from the text, so the same text always gets the same invented vector.</summary>
    public static float[] VectorFor(string text)
    {
        var random = new Random(text.Aggregate(17, (hash, character) => unchecked(hash * 31 + character)));
        return [.. Enumerable.Range(0, 768).Select(_ => (float)(random.NextDouble() * 2 - 1))];
    }
}
