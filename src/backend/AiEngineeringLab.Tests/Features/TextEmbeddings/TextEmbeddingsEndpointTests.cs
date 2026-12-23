using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AiEngineeringLab.Api.Features.TextEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure;
using AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure.Ollama;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Features.TextEmbeddings;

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

public sealed class TextEmbeddingsEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string RunUrl = "/api/labs/text-embeddings/run";
    private const string Model = "embeddinggemma:300m-qat-q4_0";

    private HttpClient CreateClient(FakeOllamaHandler handler, TimeSpan? timeout = null) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient<TextEmbeddingsOllamaClient>().ConfigurePrimaryHttpMessageHandler(() => handler);
            if (timeout is { } value) services.PostConfigure<TextEmbeddingsOptions>(options => options.Timeout = value);
        })).CreateClient();

    private static FakeOllamaHandler Answering(object body, HttpStatusCode status = HttpStatusCode.OK) =>
        new((_, _) => Task.FromResult(FakeOllamaHandler.Json(body, status)));

    private static FakeOllamaHandler Embeddings(string model, params float[][] vectors) =>
        Answering(new { model, embeddings = vectors });

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpClient client, object request)
    {
        using var response = await client.PostAsJsonAsync(RunUrl, request);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (response.StatusCode, body.RootElement.Clone());
    }

    private static string ErrorCode(JsonElement problem) =>
        Assert.Single(problem.GetProperty("errors").EnumerateArray().ToList()).GetProperty("code").GetString()!;

    // ---- Successful responses ----

    [Fact]
    public async Task Run_SendsBothPrefixedTextsOnceWithoutTruncation()
    {
        var handler = Embeddings(Model, FakeOllamaHandler.Vector(1, 0), FakeOllamaHandler.Vector(1, 1));
        using var client = CreateClient(handler);

        var (status, _) = await Send(client, new { textA = "Cachorro", textB = " Dog " });

        Assert.Equal(HttpStatusCode.OK, status);
        var (path, sent) = Assert.Single(handler.Requests);
        Assert.Equal("/api/embed", path);
        Assert.Equal(Model, sent.GetProperty("model").GetString());
        Assert.False(sent.GetProperty("truncate").GetBoolean());
        // The exact texts, in order, each with the prefix exactly once.
        Assert.Equal(
            ["task: sentence similarity | query: Cachorro", "task: sentence similarity | query:  Dog "],
            sent.GetProperty("input").EnumerateArray().Select(input => input.GetString()));
        Assert.False(sent.TryGetProperty("dimensions", out _));
    }

    [Fact]
    public async Task Run_ReturnsBothVectorsInOrderAndTheSignedSimilarity()
    {
        float[] a = FakeOllamaHandler.Vector(1, 0.5f, -0.25f);
        float[] b = FakeOllamaHandler.Vector(-1, 0.1f, 0.3f);
        using var client = CreateClient(Embeddings(Model, a, b));

        var (status, body) = await Send(client, new { textA = "A", textB = "B" });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(Model, body.GetProperty("model").GetString());
        Assert.Equal(768, body.GetProperty("dimensions").GetInt32());
        Assert.Equal(a, body.GetProperty("embeddingA").EnumerateArray().Select(value => value.GetSingle()));
        Assert.Equal(b, body.GetProperty("embeddingB").EnumerateArray().Select(value => value.GetSingle()));
        var similarity = body.GetProperty("cosineSimilarity").GetDouble();
        Assert.True(similarity < 0);
        Assert.Equal(CosineSimilarity.Calculate(a, b), similarity, 1e-12);
    }

    // ---- Validation ----

    [Fact]
    public async Task Run_InvalidTexts_DoNotCallOllama()
    {
        var handler = Embeddings(Model);
        using var client = CreateClient(handler);

        var (status, body) = await Send(client, new { textA = " ", textB = new string('x', 601) });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(
            ["TEXT_REQUIRED", "TEXT_TOO_LONG"],
            body.GetProperty("errors").EnumerateArray().Select(error => error.GetProperty("code").GetString()));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Run_MalformedJson_IsInvalidRequest()
    {
        using var client = CreateClient(Embeddings(Model));

        using var response = await client.PostAsync(RunUrl, new StringContent("{", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("INVALID_REQUEST", ErrorCode(body.RootElement));
    }

    [Fact]
    public async Task Run_HalfOfACharacterPair_IsAnInvalidRequestBeforeValidation()
    {
        // JSON can only carry a lone surrogate as an escape, which the JSON reader rejects. So the API answers
        // INVALID_REQUEST without a field; the page's own check is what shows INVALID_TEXT for the right text.
        var handler = Embeddings(Model);
        using var client = CreateClient(handler);

        using var response = await client.PostAsync(
            RunUrl, new StringContent("""{"textA":"\uD800","textB":"B"}""", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("INVALID_REQUEST", ErrorCode(body.RootElement));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task Run_BodyAboveTheLimit_IsTooLarge()
    {
        using var client = CreateClient(Embeddings(Model));

        var (status, body) = await Send(client, new { textA = new string('a', 40_000), textB = "b" });

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, status);
        Assert.Equal("INVALID_REQUEST", ErrorCode(body));
    }

    // ---- Failures of Ollama ----

    public static TheoryData<string, HttpStatusCode, string> UpstreamFailures => new()
    {
        { "not found", HttpStatusCode.ServiceUnavailable, "EMBEDDING_MODEL_NOT_AVAILABLE" },
        { "not found, pull hint", HttpStatusCode.ServiceUnavailable, "EMBEDDING_MODEL_NOT_AVAILABLE" },
        { "not found, unknown charset", HttpStatusCode.ServiceUnavailable, "EMBEDDING_MODEL_NOT_AVAILABLE" },
        { "other 404", HttpStatusCode.BadGateway, "EMBEDDING_FAILED" },
        { "404 page", HttpStatusCode.BadGateway, "EMBEDDING_FAILED" },
        { "server error", HttpStatusCode.BadGateway, "EMBEDDING_FAILED" },
        { "unreachable", HttpStatusCode.ServiceUnavailable, "EMBEDDING_SERVICE_UNAVAILABLE" },
        { "connection ends", HttpStatusCode.ServiceUnavailable, "EMBEDDING_SERVICE_UNAVAILABLE" },
        { "not json", HttpStatusCode.BadGateway, "INVALID_EMBEDDING_RESPONSE" },
        { "one vector", HttpStatusCode.BadGateway, "INVALID_EMBEDDING_RESPONSE" },
        { "three vectors", HttpStatusCode.BadGateway, "INVALID_EMBEDDING_RESPONSE" },
        { "no embeddings", HttpStatusCode.BadGateway, "INVALID_EMBEDDING_RESPONSE" },
        { "null vector", HttpStatusCode.BadGateway, "INVALID_EMBEDDING_RESPONSE" },
        { "wrong size", HttpStatusCode.BadGateway, "INVALID_EMBEDDING_RESPONSE" },
        { "zero vector", HttpStatusCode.BadGateway, "INVALID_EMBEDDING_RESPONSE" },
        { "nan literal", HttpStatusCode.BadGateway, "INVALID_EMBEDDING_RESPONSE" },
        { "infinity literal", HttpStatusCode.BadGateway, "INVALID_EMBEDDING_RESPONSE" },
        { "other model", HttpStatusCode.BadGateway, "INVALID_EMBEDDING_RESPONSE" },
    };

    private static FakeOllamaHandler Failing(string failure)
    {
        var good = FakeOllamaHandler.Vector(1, 2);
        return failure switch
        {
            // Ollama's own error text must never reach the learner.
            "not found" => Answering(new { error = "model 'secret text' not found" }, HttpStatusCode.NotFound),
            // The other wording in Ollama's server/routes.go.
            "not found, pull hint" => Answering(
                new { error = "model \"secret text\" not found, try pulling it first" }, HttpStatusCode.NotFound),
            // A 404 that does not name a missing model: a wrong address or another service on the port.
            // Ollama sends UTF-8; the declared charset is ignored, so the error is still understood.
            "not found, unknown charset" => WithCharset(
                HttpStatusCode.NotFound, "{\"error\":\"model 'secret text' not found\"}", "unknown-charset"),
            "other 404" => Answering(new { error = "path secret text not found" }, HttpStatusCode.NotFound),
            "404 page" => new((_, _) => Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("404 page not found") })),
            "server error" => Answering(new { error = "input secret text is too long" }, HttpStatusCode.InternalServerError),
            "unreachable" => new((_, _) => throw new HttpRequestException(HttpRequestError.ConnectionError)),
            // The status arrived, then the connection ended while the body was being read.
            "connection ends" => new((_, _) => Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new BrokenStream()) })),
            "not json" => new((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("<html>") })),
            "one vector" => Embeddings(Model, good),
            "three vectors" => Embeddings(Model, good, good, good),
            "no embeddings" => Answering(new { model = Model }),
            "null vector" => RawBody($"{{\"model\":\"{Model}\",\"embeddings\":[{VectorStartingWith("1")},null]}}"),
            "wrong size" => Embeddings(Model, good, [1f, 2f]),
            "zero vector" => Embeddings(Model, good, new float[768]),
            // JSON has no NaN or Infinity; a body that contains them is not valid JSON. The vectors have the
            // expected 768 values, so only the literal can make the answer invalid. (The runner's own check for
            // non-finite values is a second defense that a JSON answer cannot reach.)
            "nan literal" => RawBody(
                $"{{\"model\":\"{Model}\",\"embeddings\":[{VectorStartingWith("NaN")},{VectorStartingWith("1")}]}}"),
            "infinity literal" => RawBody(
                $"{{\"model\":\"{Model}\",\"embeddings\":[{VectorStartingWith("Infinity")},{VectorStartingWith("1")}]}}"),
            "other model" => Embeddings("embeddinggemma:latest", good, good),
            _ => throw new ArgumentOutOfRangeException(nameof(failure)),
        };
    }

    /// <summary>A JSON array of 768 values: the given first value, then zeros.</summary>
    private static string VectorStartingWith(string first) => $"[{first},{string.Join(",", Enumerable.Repeat("0", 767))}]";

    private static FakeOllamaHandler WithCharset(HttpStatusCode status, string json, string charset) =>
        new((_, _) =>
        {
            var content = new StringContent(json, Encoding.UTF8);
            content.Headers.ContentType = System.Net.Http.Headers.MediaTypeHeaderValue.Parse($"application/json; charset={charset}");
            return Task.FromResult(new HttpResponseMessage(status) { Content = content });
        });

    [Fact]
    public async Task Run_AnswerWithAnUnknownCharset_IsReadAsUtf8()
    {
        var vectors = $"[{VectorStartingWith("1")},{VectorStartingWith("2")}]";
        using var client = CreateClient(WithCharset(HttpStatusCode.OK, $"{{\"model\":\"{Model}\",\"embeddings\":{vectors}}}", "unknown-charset"));

        var (status, body) = await Send(client, new { textA = "A", textB = "B" });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(1, body.GetProperty("cosineSimilarity").GetDouble(), 1e-12);
    }

    /// <summary>A response body whose connection ends as soon as it is read.</summary>
    private sealed class BrokenStream : MemoryStream
    {
        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("connection ended");

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            throw new IOException("connection ended");

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            throw new IOException("connection ended");
    }

    [Theory]
    [InlineData("http://127.0.0.1:11434", "http://127.0.0.1:11434/", "http://127.0.0.1:11434/api/embed")]
    [InlineData("http://127.0.0.1:11434/", "http://127.0.0.1:11434/", "http://127.0.0.1:11434/api/embed")]
    [InlineData("http://proxy.test/ollama", "http://proxy.test/ollama/", "http://proxy.test/ollama/api/embed")]
    // An escaped slash stays escaped, and the slash goes at the end of the path, not after the query.
    [InlineData("http://proxy.test/a%2Fb", "http://proxy.test/a%2Fb/", "http://proxy.test/a%2Fb/api/embed")]
    [InlineData("http://proxy.test/x?k=v", "http://proxy.test/x/?k=v", "http://proxy.test/x/api/embed")]
    public void OllamaBaseUrl_AlwaysEndsWithASlash_SoItsPathIsKept(string configured, string expected, string embedUrl)
    {
        var baseAddress = TextEmbeddingsOllamaClient.WithTrailingSlash(new Uri(configured));

        Assert.Equal(expected, baseAddress.AbsoluteUri);
        Assert.Equal(embedUrl, new Uri(baseAddress, "api/embed").AbsoluteUri);
    }

    private static FakeOllamaHandler RawBody(string json) =>
        new((_, _) => Task.FromResult(
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") }));

    [Theory]
    [MemberData(nameof(UpstreamFailures))]
    public async Task Run_OllamaFailure_ReturnsAStableCodeWithoutItsText(string failure, HttpStatusCode expectedStatus, string expectedCode)
    {
        using var client = CreateClient(Failing(failure));

        using var response = await client.PostAsJsonAsync(RunUrl, new { textA = "secret text", textB = "B" });
        var text = await response.Content.ReadAsStringAsync();

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(text);
        Assert.Equal(expectedCode, ErrorCode(body.RootElement));
        Assert.Equal((int)expectedStatus, body.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("https://github.com/ai-engineering-lab/errors/upstream", body.RootElement.GetProperty("type").GetString());
        Assert.DoesNotContain("secret", text);
    }

    [Fact]
    public async Task Run_MissingModel_NamesTheConfiguredModel()
    {
        using var client = CreateClient(Failing("not found"));

        var (_, body) = await Send(client, new { textA = "A", textB = "B" });

        var error = Assert.Single(body.GetProperty("errors").EnumerateArray().ToList());
        Assert.Equal(Model, error.GetProperty("parameters").GetProperty("model").GetString());
    }

    [Fact]
    public async Task Run_SlowOllama_IsATimeout()
    {
        var handler = new FakeOllamaHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        });
        using var client = CreateClient(handler, TimeSpan.FromMilliseconds(100));

        var (status, body) = await Send(client, new { textA = "A", textB = "B" });

        Assert.Equal(HttpStatusCode.GatewayTimeout, status);
        Assert.Equal("EMBEDDING_TIMEOUT", ErrorCode(body));
    }

    [Fact]
    public async Task Client_CancelledByTheLearner_IsNotATimeout()
    {
        var handler = new FakeOllamaHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        });
        var client = new TextEmbeddingsOllamaClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://ollama.test/") },
            Options.Create(new TextEmbeddingsOptions { Timeout = TimeSpan.FromMinutes(1) }),
            NullLogger<TextEmbeddingsOllamaClient>.Instance);
        using var learner = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.EmbedAsync("A", "B", learner.Token));
    }

    [Fact]
    public async Task Run_CancelledByTheLearner_CancelsTheOllamaRequestWithoutATimeout()
    {
        var ollamaRequestStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ollamaRequestCancelled = new TaskCompletionSource();
        var handler = new FakeOllamaHandler(async (_, cancellationToken) =>
        {
            using var registration = cancellationToken.Register(() => ollamaRequestCancelled.TrySetResult());
            ollamaRequestStarted.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        });
        var logs = new CapturingLoggerProvider();
        // The lab's own time limit is far away, so only the learner's cancellation can stop the request.
        using var client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging => logging.AddProvider(logs));
            builder.ConfigureTestServices(services =>
            {
                services.AddHttpClient<TextEmbeddingsOllamaClient>().ConfigurePrimaryHttpMessageHandler(() => handler);
                services.PostConfigure<TextEmbeddingsOptions>(options => options.Timeout = TimeSpan.FromMinutes(5));
            });
        }).CreateClient();
        using var learner = new CancellationTokenSource();

        // The learner cancels only once the request has reached Ollama, so a slow start of the test server cannot
        // make the cancellation happen before there is an Ollama request to cancel.
        var request = client.PostAsJsonAsync(RunUrl, new { textA = "A", textB = "B" }, learner.Token);
        await ollamaRequestStarted.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await learner.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);

        await ollamaRequestCancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
        // The endpoint ends quietly: an information entry, no error and no timeout.
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (!logs.Entries.Any(entry => entry.Contains("cancelled by the client")) && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20);
        }
        Assert.Contains(logs.Entries, entry => entry.Contains("cancelled by the client"));
        Assert.DoesNotContain(logs.Entries, entry => entry.Contains("Text embeddings failed") || entry.Contains("did not answer within"));
    }

    [Fact]
    public async Task Run_UnexpectedFailure_IsAServerErrorWithAStableCode_AndNoTextInTheLogs()
    {
        var logs = new CapturingLoggerProvider();
        var handler = new FakeOllamaHandler((_, _) => throw new InvalidOperationException("secret text"));
        using var client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging => logging.AddProvider(logs));
            builder.ConfigureTestServices(services =>
                services.AddHttpClient<TextEmbeddingsOllamaClient>().ConfigurePrimaryHttpMessageHandler(() => handler));
        }).CreateClient();

        using var response = await client.PostAsJsonAsync(RunUrl, new { textA = "secret text", textB = "B" });
        var text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        using var body = JsonDocument.Parse(text);
        Assert.Equal("EMBEDDING_FAILED", ErrorCode(body.RootElement));
        Assert.DoesNotContain("secret", text);
        Assert.Contains(logs.Entries, entry => entry.Contains(nameof(InvalidOperationException)));
        Assert.DoesNotContain(logs.Entries, entry => entry.Contains("secret"));
    }

    /// <summary>Keeps every log message, with the message of any exception attached to it.</summary>
    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        public System.Collections.Concurrent.ConcurrentQueue<string> Entries { get; } = new();

        public ILogger CreateLogger(string categoryName) => new Logger(Entries);

        public void Dispose() { }

        private sealed class Logger(System.Collections.Concurrent.ConcurrentQueue<string> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                entries.Enqueue($"{formatter(state, exception)} {exception}");
        }
    }

    [Fact]
    public async Task OtherLabs_WorkWithoutOllama()
    {
        // The default configuration points at an Ollama that is not running during the tests.
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/labs/vectorization/run", new { documents = new[] { "a b" }, strategy = "bagOfWords", ngramSize = (int?)null });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
