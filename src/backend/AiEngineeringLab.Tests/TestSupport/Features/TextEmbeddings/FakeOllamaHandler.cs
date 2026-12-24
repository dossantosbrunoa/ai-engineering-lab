using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AiEngineeringLab.Tests.TestSupport.Features.TextEmbeddings;

/// <summary>
/// A test double that plays Ollama's role. Every value it returns is invented for the test; these tests never
/// run a model and say nothing about the meaning of real embeddings.
/// </summary>
public sealed class FakeOllamaHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer)
    : HttpMessageHandler
{
    public List<(string Path, JsonElement Body)> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
        Requests.Add((request.RequestUri!.AbsolutePath, body.RootElement.Clone()));
        return await answer(request, cancellationToken);
    }

    public static HttpResponseMessage Json(object value, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = JsonContent.Create(value) };

    /// <summary>A 768-value vector whose first values are given and the rest zero.</summary>
    public static float[] Vector(params float[] start) => [.. start, .. new float[768 - start.Length]];
}
