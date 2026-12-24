using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;
using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure;
using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure.Ollama;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace AiEngineeringLab.Tests.Features.LanguageModelInference;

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

public sealed class LanguageModelInferenceEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string RunUrl = "/api/labs/language-model-inference/run";

    private static readonly object GreedyRequest = new { text = "The sky is", selection = "greedy", maxNewTokens = 2 };

    private WebApplicationFactory<Program> App(FakeGenerateHandler handler, TimeSpan? timeout = null, TimeProvider? clock = null) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient<LanguageModelInferenceOllamaClient>().ConfigurePrimaryHttpMessageHandler(() => handler);
            if (timeout is { } value) services.PostConfigure<LanguageModelInferenceOptions>(options => options.Timeout = value);
            if (clock is not null) services.AddSingleton(clock);
        }));

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpClient client, object request)
    {
        using var response = await client.PostAsJsonAsync(RunUrl, request);
        var text = await response.Content.ReadAsStringAsync();
        using var body = JsonDocument.Parse(text.Length == 0 ? "null" : text);
        return (response.StatusCode, body.RootElement.Clone());
    }

    private static IReadOnlyList<string> Codes(JsonElement problem) =>
        problem.GetProperty("errors").EnumerateArray().Select(error => error.GetProperty("code").GetString()!).ToList();

    // ---- Successful runs ----

    [Fact]
    public async Task Greedy_SendsTheExactRequest_AndReturnsTheTrace()
    {
        var handler = FakeGenerateHandler.Ollama();
        using var app = App(handler);
        using var client = app.CreateClient();

        var (status, body) = await Send(client, new { text = "  The sky is", selection = "greedy", temperature = 0.9, seed = 7, maxNewTokens = 2 });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(["/api/tags", "/api/generate"], handler.Requests.Select(r => r.Path));

        var sent = handler.Requests[1].Body!.Value;
        Assert.Equal("qwen3:4b", sent.GetProperty("model").GetString());
        Assert.Equal("  The sky is", sent.GetProperty("prompt").GetString());
        Assert.True(sent.GetProperty("raw").GetBoolean());
        Assert.False(sent.GetProperty("stream").GetBoolean());
        Assert.True(sent.GetProperty("logprobs").GetBoolean());
        Assert.Equal(5, sent.GetProperty("top_logprobs").GetInt32());
        Assert.False(sent.TryGetProperty("think", out _));
        Assert.False(sent.TryGetProperty("stop", out _));
        var options = sent.GetProperty("options");
        Assert.Equal(0, options.GetProperty("temperature").GetDouble()); // greedy ignores the 0.9 that was sent
        Assert.Equal(42, options.GetProperty("seed").GetInt64());
        Assert.Equal(2, options.GetProperty("num_predict").GetInt32());
        Assert.Equal(20, options.GetProperty("top_k").GetInt32());
        Assert.Equal(0.95, options.GetProperty("top_p").GetDouble());
        Assert.Equal(0, options.GetProperty("min_p").GetDouble());
        Assert.Equal(1, options.GetProperty("repeat_penalty").GetDouble());
        Assert.Equal(4096, options.GetProperty("num_ctx").GetInt32());

        Assert.Equal("  The sky is", body.GetProperty("input").GetProperty("text").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("input").GetProperty("temperature").ValueKind);
        Assert.Equal(0, body.GetProperty("settings").GetProperty("temperature").GetDouble());
        Assert.True(body.GetProperty("model").GetProperty("validated").GetBoolean());
        Assert.Equal(" blue.", body.GetProperty("generatedText").GetString());
        Assert.Equal("length", body.GetProperty("stopReason").GetString());
        Assert.Equal(1.5, body.GetProperty("totalDurationSeconds").GetDouble());

        var steps = body.GetProperty("steps").EnumerateArray().ToList();
        Assert.Equal(2, steps.Count);
        Assert.Equal(" blue", steps[0].GetProperty("text").GetString());
        Assert.Equal(0, steps[0].GetProperty("selectedRank").GetInt32());
        Assert.Equal(0.25, steps[0].GetProperty("otherProbability").GetDouble(), 12);
    }

    [Fact]
    public async Task Sampling_SendsTheLearnersTemperatureAndSeed()
    {
        var handler = FakeGenerateHandler.Ollama();
        using var app = App(handler);
        using var client = app.CreateClient();

        var (status, body) = await Send(client, new { text = "The sky is", selection = "sampling", temperature = 0.7, seed = 123, maxNewTokens = 16 });

        Assert.Equal(HttpStatusCode.OK, status);
        var options = handler.Requests[1].Body!.Value.GetProperty("options");
        Assert.Equal(0.7, options.GetProperty("temperature").GetDouble());
        Assert.Equal(123, options.GetProperty("seed").GetInt64());
        Assert.Equal(16, options.GetProperty("num_predict").GetInt32());
        Assert.Equal(123, body.GetProperty("input").GetProperty("seed").GetInt64());
    }

    [Theory]
    [InlineData("sha256:359D7DD4BCDAB3D86B87D73AC27966F4DBB9F5EFDFCC75D34A8764A09474FAE7", true)]
    [InlineData("0edcdef34593000000000000000000000000000000000000000000000000000", false)]
    [InlineData("", false)]
    public async Task ADifferentDigest_IsReportedButDoesNotBlock(string digest, bool validated)
    {
        using var app = App(FakeGenerateHandler.Ollama(tags: FakeGenerateHandler.Tags(digest)));
        using var client = app.CreateClient();

        var (status, body) = await Send(client, GreedyRequest);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(validated, body.GetProperty("model").GetProperty("validated").GetBoolean());
    }

    [Fact]
    public async Task AMissingEvaluatedDigest_IsNotValidated_InsteadOfFailing()
    {
        using var app = App(FakeGenerateHandler.Ollama()).WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.PostConfigure<LanguageModelInferenceOptions>(options => options.EvaluatedModelDigest = null!)));
        using var client = app.CreateClient();

        var (status, body) = await Send(client, GreedyRequest);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.False(body.GetProperty("model").GetProperty("validated").GetBoolean());
        Assert.Equal("", body.GetProperty("model").GetProperty("evaluatedDigest").GetString());
    }

    // ---- Options validated at start-up ----

    [Theory]
    [InlineData("LanguageModelInference:OllamaBaseUrl", "relative/path", "OllamaBaseUrl")]
    [InlineData("LanguageModelInference:Model", " ", "Model")]
    [InlineData("LanguageModelInference:Timeout", "00:00:00", "Timeout")]
    public void InvalidOptions_AreRefused(string key, string value, string named)
    {
        var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [key] = value })
            .Build();
        using var provider = new ServiceCollection().AddLanguageModelInference(configuration).BuildServiceProvider();

        var error = Assert.Throws<Microsoft.Extensions.Options.OptionsValidationException>(
            () => provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<LanguageModelInferenceOptions>>().Value);
        Assert.Contains(error.Failures, failure => failure.Contains(named, StringComparison.Ordinal));
    }

    [Fact]
    public void TheDefaultOptions_AreValid()
    {
        var configuration = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
        using var provider = new ServiceCollection().AddLanguageModelInference(configuration).BuildServiceProvider();

        var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<LanguageModelInferenceOptions>>().Value;
        Assert.Equal("qwen3:4b", options.Model);
    }

    // ---- Request errors ----

    [Fact]
    public async Task InvalidValues_Are400WithFieldCodes_AndOllamaIsNotCalled()
    {
        var handler = FakeGenerateHandler.Ollama();
        using var app = App(handler);
        using var client = app.CreateClient();

        var (status, body) = await Send(client, new { text = "", selection = "sampling", temperature = 2, seed = -1, maxNewTokens = 40 });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(["TEXT_REQUIRED", "TEMPERATURE_OUT_OF_RANGE", "SEED_OUT_OF_RANGE", "MAX_NEW_TOKENS_OUT_OF_RANGE"], Codes(body));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task UnreadableOrTooLargeBodies_AreInvalidRequest()
    {
        using var app = App(FakeGenerateHandler.Ollama());
        using var client = app.CreateClient();

        using var malformed = await client.PostAsync(RunUrl, new StringContent("{ not json", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        Assert.Equal(["INVALID_REQUEST"], Codes(JsonDocument.Parse(await malformed.Content.ReadAsStringAsync()).RootElement));

        using var tooLarge = await client.PostAsync(RunUrl, new StringContent(
            $"{{\"text\":\"{new string('a', 40_000)}\"}}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, tooLarge.StatusCode);
        Assert.Equal(["INVALID_REQUEST"], Codes(JsonDocument.Parse(await tooLarge.Content.ReadAsStringAsync()).RootElement));
    }

    // ---- Ollama errors ----

    [Fact]
    public async Task ModelNotInTheList_IsModelNotAvailable_WithoutGenerating()
    {
        var handler = FakeGenerateHandler.Ollama(tags: new { models = Array.Empty<object>() });
        using var app = App(handler);
        using var client = app.CreateClient();

        var (status, body) = await Send(client, GreedyRequest);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal(["INFERENCE_MODEL_NOT_AVAILABLE"], Codes(body));
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task ModelRemovedBeforeGenerating_IsModelNotAvailable()
    {
        using var app = App(FakeGenerateHandler.Ollama(generated: new { error = "model 'qwen3:4b' not found" }, generateStatus: HttpStatusCode.NotFound));
        using var client = app.CreateClient();

        var (status, body) = await Send(client, GreedyRequest);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal(["INFERENCE_MODEL_NOT_AVAILABLE"], Codes(body));
    }

    [Fact]
    public async Task OllamaUnreachable_IsServiceUnavailable()
    {
        using var app = App(new FakeGenerateHandler((_, _) => throw new HttpRequestException("refused")));
        using var client = app.CreateClient();

        var (status, body) = await Send(client, GreedyRequest);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal(["INFERENCE_SERVICE_UNAVAILABLE"], Codes(body));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task OllamaErrorStatus_IsInferenceFailed(HttpStatusCode upstream)
    {
        using var app = App(FakeGenerateHandler.Ollama(generated: new { error = "something" }, generateStatus: upstream));
        using var client = app.CreateClient();

        var (status, body) = await Send(client, GreedyRequest);

        Assert.Equal(HttpStatusCode.BadGateway, status);
        Assert.Equal(["INFERENCE_FAILED"], Codes(body));
    }

    [Fact]
    public async Task UnexpectedAnswers_AreInvalidResponses()
    {
        using var notJson = App(new FakeGenerateHandler((request, _) => Task.FromResult(request.RequestUri!.AbsolutePath.EndsWith("/api/tags")
            ? FakeGenerateHandler.Json(FakeGenerateHandler.Tags())
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html>", Encoding.UTF8, "text/html") })));
        var (status, body) = await Send(notJson.CreateClient(), GreedyRequest);
        Assert.Equal(HttpStatusCode.BadGateway, status);
        Assert.Equal(["INVALID_INFERENCE_RESPONSE"], Codes(body));

        using var unfinished = App(FakeGenerateHandler.Ollama(generated: new { response = "x", done = false }));
        (status, body) = await Send(unfinished.CreateClient(), GreedyRequest);
        Assert.Equal(HttpStatusCode.BadGateway, status);
        Assert.Equal(["INVALID_INFERENCE_RESPONSE"], Codes(body));

        // exp(800) is not a finite number, so there is no probability to show.
        using var impossible = App(FakeGenerateHandler.Ollama(generated: new
        {
            response = "x", done = true, logprobs = new[] { new { token = "x", logprob = 800.0 } },
        }));
        (status, body) = await Send(impossible.CreateClient(), GreedyRequest);
        Assert.Equal(HttpStatusCode.BadGateway, status);
        Assert.Equal(["INVALID_INFERENCE_RESPONSE"], Codes(body));

        using var noList = App(FakeGenerateHandler.Ollama(tags: new { }));
        (status, body) = await Send(noList.CreateClient(), GreedyRequest);
        Assert.Equal(HttpStatusCode.BadGateway, status);
        Assert.Equal(["INVALID_INFERENCE_RESPONSE"], Codes(body));
    }

    // ---- Time budget, cancellation and the gate ----

    [Fact]
    public async Task SlowOllama_IsATimeoutWithTheLabsCode_AndReleasesTheGate()
    {
        var handler = new FakeGenerateHandler(async (request, token) =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/api/tags")) return FakeGenerateHandler.Json(FakeGenerateHandler.Tags());
            await Task.Delay(Timeout.Infinite, token);
            throw new InvalidOperationException("unreachable");
        });
        using var app = App(handler, TimeSpan.FromMilliseconds(300));
        using var client = app.CreateClient();

        var (status, body) = await Send(client, GreedyRequest);

        Assert.Equal(HttpStatusCode.GatewayTimeout, status);
        Assert.Equal(["INFERENCE_TIMEOUT"], Codes(body));
        using var lease = app.Services.GetRequiredService<OperationGate>().TryEnter();
        Assert.NotNull(lease);
    }

    [Fact]
    public async Task OneBudget_CoversTheModelListAndTheGeneration()
    {
        // Each upstream call takes 250 ms of a fake clock: below a 400 ms budget alone, above it together. Advancing the
        // fake clock fires the budget's timer at once, so the result does not depend on how busy the machine is.
        var clock = new FakeTimeProvider();
        var handler = new FakeGenerateHandler((request, token) =>
        {
            clock.Advance(TimeSpan.FromMilliseconds(250));
            token.ThrowIfCancellationRequested();
            return Task.FromResult(request.RequestUri!.AbsolutePath.EndsWith("/api/tags")
                ? FakeGenerateHandler.Json(FakeGenerateHandler.Tags())
                : FakeGenerateHandler.Json(FakeGenerateHandler.Generated()));
        });
        using var app = App(handler, TimeSpan.FromMilliseconds(400), clock);

        var (status, body) = await Send(app.CreateClient(), GreedyRequest);

        Assert.Equal(HttpStatusCode.GatewayTimeout, status);
        Assert.Equal(["INFERENCE_TIMEOUT"], Codes(body));
    }

    [Fact]
    public async Task ACancelledRequest_CancelsTheCallToOllama_AndReleasesTheGate()
    {
        var generationStarted = new TaskCompletionSource();
        var generationCancelled = new TaskCompletionSource();
        var handler = new FakeGenerateHandler(async (request, token) =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/api/tags")) return FakeGenerateHandler.Json(FakeGenerateHandler.Tags());
            generationStarted.TrySetResult();
            try
            {
                await Task.Delay(Timeout.Infinite, token);
            }
            catch (OperationCanceledException)
            {
                generationCancelled.TrySetResult();
                throw;
            }

            throw new InvalidOperationException("unreachable");
        });
        using var app = App(handler, TimeSpan.FromMinutes(1));
        using var client = app.CreateClient();

        using var learner = new CancellationTokenSource();
        var run = client.PostAsJsonAsync(RunUrl, GreedyRequest, learner.Token);
        // Cancel only once the generation has started: after a fixed time, a slow first request may not be there yet.
        await generationStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await learner.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);

        await generationCancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
        // The gate is released once the endpoint has returned; give it a moment after the cancellation.
        IDisposable? lease = null;
        for (var attempt = 0; attempt < 50 && lease is null; attempt++)
        {
            lease = app.Services.GetRequiredService<OperationGate>().TryEnter();
            if (lease is null) await Task.Delay(100);
        }

        Assert.NotNull(lease);
        lease!.Dispose();
    }

    [Fact]
    public async Task ASecondRun_WhileOneIsRunning_IsBusy()
    {
        var release = new TaskCompletionSource();
        var handler = new FakeGenerateHandler(async (request, token) =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/api/tags")) return FakeGenerateHandler.Json(FakeGenerateHandler.Tags());
            await release.Task.WaitAsync(token);
            return FakeGenerateHandler.Json(FakeGenerateHandler.Generated());
        });
        using var app = App(handler);
        using var client = app.CreateClient();

        var first = Send(client, GreedyRequest);
        // Wait until the first run holds the gate (it has reached Ollama), but fail instead of hanging if it never does.
        using (var waiting = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
        {
            while (handler.Requests.Count < 2) await Task.Delay(20, waiting.Token);
        }

        var (status, body) = await Send(client, GreedyRequest);
        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal(["OPERATION_BUSY"], Codes(body));

        release.SetResult();
        Assert.Equal(HttpStatusCode.OK, (await first).Status);
        Assert.Equal(HttpStatusCode.OK, (await Send(client, GreedyRequest)).Status);
    }

    [Fact]
    public async Task AFailedRun_ReleasesTheGate()
    {
        using var app = App(new FakeGenerateHandler((_, _) => throw new HttpRequestException("refused")));
        using var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Send(client, GreedyRequest)).Status);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Send(client, GreedyRequest)).Status);
    }
}
