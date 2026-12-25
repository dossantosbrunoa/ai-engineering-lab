using System.Net;
using System.Text.Json;
using AiEngineeringLab.Infrastructure.Configuration;
using AiEngineeringLab.Infrastructure.Ollama;
using AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Unit.Infrastructure.Ollama;

public sealed class VectorSearchOllamaClientTests
{
    private static VectorSearchOllamaClient Client(HttpMessageHandler handler, TimeSpan? timeout = null) => new(
        new HttpClient(handler) { BaseAddress = new Uri("http://ollama.test/"), Timeout = Timeout.InfiniteTimeSpan },
        Options.Create(new VectorSearchOptions { Timeout = timeout ?? TimeSpan.FromSeconds(5) }),
        NullLogger<VectorSearchOllamaClient>.Instance);

    [Fact]
    public async Task Embed_SendsEveryTextWithTheDocumentPrefixOnceInOrderWithoutTruncation()
    {
        var handler = new FakeVectorOllama();

        var result = await Client(handler).EmbedDocumentsAsync(["Primeiro texto", " second "], CancellationToken.None);

        Assert.Null(result.ErrorCode);
        Assert.Equal(2, result.Embeddings!.Count);
        var (path, body) = Assert.Single(handler.Requests);
        Assert.Equal("/api/embed", path);
        Assert.Equal(FakeVectorOllama.Model, body!.Value.GetProperty("model").GetString());
        Assert.False(body.Value.GetProperty("truncate").GetBoolean());
        Assert.Equal(
            ["title: none | text: Primeiro texto", "title: none | text:  second "],
            body.Value.GetProperty("input").EnumerateArray().Select(input => input.GetString()));
        Assert.Equal(FakeVectorOllama.VectorFor("title: none | text: Primeiro texto"), result.Embeddings[0]);
    }

    [Fact]
    public async Task EmbedQuery_SendsTheUnchangedTextWithTheQueryPrefixOnce()
    {
        var handler = new FakeVectorOllama();

        var result = await Client(handler).EmbedQueryAsync(" energia solar ", CancellationToken.None);

        Assert.Null(result.ErrorCode);
        var (path, body) = Assert.Single(handler.Requests);
        Assert.Equal("/api/embed", path);
        Assert.False(body!.Value.GetProperty("truncate").GetBoolean());
        Assert.Equal(["task: search result | query:  energia solar "], body.Value.GetProperty("input").EnumerateArray().Select(input => input.GetString()));
        Assert.Equal(FakeVectorOllama.VectorFor("task: search result | query:  energia solar "), Assert.Single(result.Embeddings!));
    }

    [Fact]
    public async Task Embed_RejectsWrongCountDimensionsValuesOrModel()
    {
        async Task<string?> Code(object answer) =>
            (await Client(new FakeVectorOllama((_, _) => FakeVectorOllama.Json(answer))).EmbedDocumentsAsync(["a", "b"], CancellationToken.None)).ErrorCode;

        var good = FakeVectorOllama.VectorFor("x");
        Assert.Equal("INVALID_EMBEDDING_RESPONSE", await Code(new { model = FakeVectorOllama.Model, embeddings = new[] { good } }));
        Assert.Equal("INVALID_EMBEDDING_RESPONSE", await Code(new { model = FakeVectorOllama.Model, embeddings = new[] { good, good[..767] } }));
        Assert.Equal("INVALID_EMBEDDING_RESPONSE", await Code(new { model = FakeVectorOllama.Model, embeddings = new[] { good, new float[768] } }));
        Assert.Equal("INVALID_EMBEDDING_RESPONSE", await Code(new { model = "other:tag", embeddings = new[] { good, good } }));
        Assert.Equal("INVALID_EMBEDDING_RESPONSE", await Code(new { model = FakeVectorOllama.Model }));
    }

    [Fact]
    public async Task Digest_IsReadFromTheModelList()
    {
        var result = await Client(new FakeVectorOllama()).GetModelDigestAsync(CancellationToken.None);
        Assert.Equal((FakeVectorOllama.Digest, (string?)null), (result.Digest, result.ErrorCode));

        var missing = await Client(new FakeVectorOllama((_, _) => FakeVectorOllama.Json(new { models = Array.Empty<object>() })))
            .GetModelDigestAsync(CancellationToken.None);
        Assert.Equal("EMBEDDING_MODEL_NOT_AVAILABLE", missing.ErrorCode);

        var noDigest = await Client(new FakeVectorOllama((_, _) => FakeVectorOllama.Json(new { models = new[] { new { name = FakeVectorOllama.Model, digest = " " } } })))
            .GetModelDigestAsync(CancellationToken.None);
        Assert.Equal((null, "INVALID_EMBEDDING_RESPONSE"), (noDigest.Digest, noDigest.ErrorCode));
    }

    [Fact]
    public async Task Embed_MapsMissingModelOtherErrorsAndUnreachableService()
    {
        var missingModel = new FakeVectorOllama((_, _) => FakeVectorOllama.Json(new { error = "model 'x' not found" }, HttpStatusCode.NotFound));
        Assert.Equal("EMBEDDING_MODEL_NOT_AVAILABLE", (await Client(missingModel).EmbedDocumentsAsync(["a"], CancellationToken.None)).ErrorCode);

        var tooLong = new FakeVectorOllama((_, _) => FakeVectorOllama.Json(new { error = "the input length exceeds the context length" }, HttpStatusCode.BadRequest));
        Assert.Equal("EMBEDDING_FAILED", (await Client(tooLong).EmbedDocumentsAsync(["a"], CancellationToken.None)).ErrorCode);

        var unreachable = new FakeVectorOllama((_, _) => throw new HttpRequestException("refused"));
        Assert.Equal("EMBEDDING_SERVICE_UNAVAILABLE", (await Client(unreachable).EmbedDocumentsAsync(["a"], CancellationToken.None)).ErrorCode);

        var notJson = new FakeVectorOllama((_, _) => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("not json") });
        Assert.Equal("INVALID_EMBEDDING_RESPONSE", (await Client(notJson).EmbedDocumentsAsync(["a"], CancellationToken.None)).ErrorCode);
    }

    private sealed class SlowHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        }
    }

    [Fact]
    public async Task Embed_TimeoutIsReportedButCancellationIsNot()
    {
        var timedOut = await Client(new SlowHandler(), TimeSpan.FromMilliseconds(50)).EmbedDocumentsAsync(["a"], CancellationToken.None);
        Assert.Equal("EMBEDDING_TIMEOUT", timedOut.ErrorCode);

        using var cancelled = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Client(new SlowHandler(), TimeSpan.FromSeconds(30)).EmbedDocumentsAsync(["a"], cancelled.Token));
    }

    private sealed class DelayedHandler(TimeSpan delay) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(delay, cancellationToken);
            using var document = System.Text.Json.JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            return FakeVectorOllama.Default(request.RequestUri!.AbsolutePath, document.RootElement.Clone());
        }
    }

    [Fact]
    public async Task EmbedDocuments_UsesTheTimeLimitItIsGiven()
    {
        // The background loading gives a longer limit than the one of a learner's request.
        var client = Client(new DelayedHandler(TimeSpan.FromMilliseconds(300)), TimeSpan.FromMilliseconds(50));
        Assert.Equal("EMBEDDING_TIMEOUT", (await client.EmbedDocumentsAsync(["a"], CancellationToken.None)).ErrorCode);
        Assert.Null((await client.EmbedDocumentsAsync(["a"], CancellationToken.None, TimeSpan.FromSeconds(30))).ErrorCode);
        Assert.Equal("EMBEDDING_TIMEOUT", (await Client(new SlowHandler(), TimeSpan.FromSeconds(30))
            .EmbedDocumentsAsync(["a"], CancellationToken.None, TimeSpan.FromMilliseconds(50))).ErrorCode);
    }
}
