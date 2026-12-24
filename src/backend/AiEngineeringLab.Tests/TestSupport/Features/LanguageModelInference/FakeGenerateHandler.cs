using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AiEngineeringLab.Tests.TestSupport.Features.LanguageModelInference;

/// <summary>
/// A test double that plays Ollama's role for LAB-008: GET /api/tags and POST /api/generate. Every value it returns is
/// invented for the test; these tests never run a model.
/// </summary>
public sealed class FakeGenerateHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer)
    : HttpMessageHandler
{
    public List<(HttpMethod Method, string Path, JsonElement? Body)> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        JsonElement? body = null;
        if (request.Content is not null)
        {
            using var document = JsonDocument.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
            body = document.RootElement.Clone();
        }

        lock (Requests) Requests.Add((request.Method, request.RequestUri!.AbsolutePath, body));
        return await answer(request, cancellationToken);
    }

    public static HttpResponseMessage Json(object value, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = JsonContent.Create(value) };

    public const string EvaluatedDigest = "359d7dd4bcdab3d86b87d73ac27966f4dbb9f5efdfcc75d34a8764a09474fae7";

    public static object Tags(string digest = EvaluatedDigest) =>
        new { models = new[] { new { name = "qwen3:4b", model = "qwen3:4b", digest } } };

    /// <summary>A synthetic two-step answer: " blue" then ".", each with two candidates.</summary>
    public static object Generated(string doneReason = "length") => new
    {
        model = "qwen3:4b",
        response = " blue.",
        done = true,
        done_reason = doneReason,
        eval_count = 2,
        prompt_eval_count = 3,
        total_duration = 1_500_000_000L,
        load_duration = 500_000_000L,
        logprobs = new[]
        {
            new { token = " blue", logprob = Math.Log(0.5), bytes = new[] { 32, 98, 108, 117, 101 }, top_logprobs = new[]
            {
                new { token = " blue", logprob = Math.Log(0.5), bytes = new[] { 32, 98, 108, 117, 101 } },
                new { token = " a", logprob = Math.Log(0.25), bytes = new[] { 32, 97 } },
            } },
            new { token = ".", logprob = Math.Log(0.9), bytes = new[] { 46 }, top_logprobs = new[]
            {
                new { token = ".", logprob = Math.Log(0.9), bytes = new[] { 46 } },
                new { token = ",", logprob = Math.Log(0.05), bytes = new[] { 44 } },
            } },
        },
    };

    /// <summary>Answers the model list with <paramref name="tags"/> and the generation with <paramref name="generated"/>.</summary>
    public static FakeGenerateHandler Ollama(object? tags = null, object? generated = null, HttpStatusCode generateStatus = HttpStatusCode.OK) =>
        new((request, _) => Task.FromResult(request.RequestUri!.AbsolutePath.EndsWith("/api/tags")
            ? Json(tags ?? Tags())
            : Json(generated ?? Generated(), generateStatus)));
}
