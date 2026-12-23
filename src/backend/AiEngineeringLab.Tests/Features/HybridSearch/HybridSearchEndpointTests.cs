using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Ollama;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Features.HybridSearch;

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

/// <summary>
/// Endpoint tests that need no database and no Ollama: the database address points to a closed local port, and
/// Ollama is a test double. They run in the default test run and in CI.
/// </summary>
public sealed class HybridSearchEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Prefix = "/api/labs/hybrid-search/";

    // Nothing listens on port 1, so every connection attempt fails at once.
    private const string ClosedDatabase = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=2";

    private const string ValidExamples =
        """{"corpus_sha256":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","examples":[{"id":"e1","text":"one","language":"en","category":"exact","judgments":[{"source_id":"en:1:0:f1","grade":2}]}]}""";

    private WebApplicationFactory<Program> App(string? corpusDirectory = null) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<HybridSearchOptions>(options =>
            {
                options.ConnectionString = ClosedDatabase;
                if (corpusDirectory is not null) options.CorpusDirectory = corpusDirectory;
            });
            services.AddHttpClient<HybridSearchOllamaClient>().ConfigurePrimaryHttpMessageHandler(() => new FakeHybridOllama());
        }));

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Post(HttpClient client, string path, object body)
    {
        using var response = await client.PostAsJsonAsync(Prefix + path, body);
        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content.Length == 0 ? "{}" : content);
        return (response.StatusCode, document.RootElement.Clone());
    }

    private static string[] Codes(JsonElement problem) =>
        [.. problem.GetProperty("errors").EnumerateArray().Select(error => error.GetProperty("code").GetString()!)];

    [Fact]
    public async Task Status_ReportsAnUnreachableDatabaseWithoutFailing()
    {
        using var client = App(HybridCorpusFixture.Write(HybridCorpusFixture.Lines(20), ValidExamples)).CreateClient();

        var (status, body) = await Post(client, "status", new { });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.False(body.GetProperty("databaseReachable").GetBoolean());
        // Without a database there is nothing stored to compare with the corpus.
        Assert.False(body.GetProperty("storedCorpusMismatch").GetBoolean());
        Assert.True(body.GetProperty("corpus").GetProperty("available").GetBoolean());
        Assert.Equal(20, body.GetProperty("corpus").GetProperty("count").GetInt32());
        Assert.Equal("wikipedia-revisions", body.GetProperty("corpus").GetProperty("source").GetString());
        Assert.Equal("title: none | text: {content}", body.GetProperty("embeddingProfile").GetString());
        Assert.Empty(body.GetProperty("examples").EnumerateArray());
        Assert.Equal("collectionNotReady", body.GetProperty("examplesUnavailable").GetString());
        Assert.False(body.GetProperty("seed").GetProperty("running").GetBoolean());
    }

    [Theory]
    [InlineData(null, "missing")]
    [InlineData("{ broken", "invalid")]
    public async Task Status_ReportsWhyTheExamplesAreUnavailable(string? examples, string reason)
    {
        using var client = App(HybridCorpusFixture.Write(HybridCorpusFixture.Lines(20), examples)).CreateClient();

        var (_, body) = await Post(client, "status", new { });

        Assert.Equal(reason, body.GetProperty("examplesUnavailable").GetString());
    }

    [Fact]
    public async Task Status_ReportsAMissingAndAnInvalidCorpus()
    {
        using var missing = App(Path.Combine(Path.GetTempPath(), "lab005-missing-" + Guid.NewGuid())).CreateClient();
        var (_, body) = await Post(missing, "status", new { });
        Assert.Equal("CORPUS_MISSING", body.GetProperty("corpus").GetProperty("errorCode").GetString());

        using var small = App(HybridCorpusFixture.Write(HybridCorpusFixture.Lines(5))).CreateClient();
        (_, body) = await Post(small, "status", new { });
        Assert.Equal("CORPUS_INVALID", body.GetProperty("corpus").GetProperty("errorCode").GetString());
        Assert.Equal("count", body.GetProperty("corpus").GetProperty("reason").GetString());
    }

    [Fact]
    public async Task Search_ValidatesTextAndK_BeforeAnythingElse()
    {
        using var client = App().CreateClient();

        var (status, body) = await Post(client, "search", new { text = " ", k = 20 });
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(["TEXT_REQUIRED", "K_OUT_OF_RANGE"], Codes(body));
        Assert.Equal([5, 10], body.GetProperty("errors")[1].GetProperty("parameters").GetProperty("allowed").EnumerateArray().Select(value => value.GetInt32()));

        (status, body) = await Post(client, "search", new { text = new string('a', 601), k = 5 });
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(["TEXT_TOO_LONG"], Codes(body));
    }

    [Fact]
    public async Task Search_WithAnUnreachableDatabase_GivesAStableCode()
    {
        using var client = App().CreateClient();

        var (status, body) = await Post(client, "search", new { text = "Which planet?", k = 5 });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal(["DATABASE_UNAVAILABLE"], Codes(body));
        Assert.DoesNotContain("Which planet", body.ToString());
    }

    [Theory]
    [InlineData("setup")]
    [InlineData("seed/start")]
    public async Task DatabaseActions_WithAnUnreachableDatabase_GiveAStableCode(string path)
    {
        using var client = App(HybridCorpusFixture.Write(HybridCorpusFixture.Lines(20))).CreateClient();

        var (status, body) = await Post(client, path, new { });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal(["DATABASE_UNAVAILABLE"], Codes(body));
    }

    [Fact]
    public async Task SeedProgressAndCancel_WithNothingRunning_AreIdle()
    {
        using var client = App().CreateClient();

        var (_, progress) = await Post(client, "seed/progress", new { });
        var (_, cancel) = await Post(client, "seed/cancel", new { });

        Assert.False(progress.GetProperty("running").GetBoolean());
        Assert.False(cancel.GetProperty("cancelRequested").GetBoolean());
    }

    [Fact]
    public async Task ABodyOver32KiB_IsRejected()
    {
        using var client = App().CreateClient();

        var (status, body) = await Post(client, "search", new { text = new string('a', 40 * 1024), k = 5 });

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, status);
        Assert.Equal(["INVALID_REQUEST"], Codes(body));
    }
}

public sealed class HybridSearchOllamaClientTests
{
    private static HybridSearchOllamaClient Client(HttpMessageHandler handler, TimeSpan? timeout = null) => new(
        new HttpClient(handler) { BaseAddress = new Uri("http://ollama.test/"), Timeout = Timeout.InfiniteTimeSpan },
        Options.Create(timeout is { } limit ? new HybridSearchOptions { Timeout = limit } : new HybridSearchOptions()),
        NullLogger<HybridSearchOllamaClient>.Instance);

    /// <summary>An Ollama that never answers: only the time limit or the caller's cancellation ends the request.</summary>
    private sealed class SlowHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        }
    }

    [Fact]
    public async Task Embed_TimeoutIsReportedButTheCallersCancellationIsNot()
    {
        // The learner's search uses the request limit (Timeout).
        var timedOut = await Client(new SlowHandler(), TimeSpan.FromMilliseconds(50)).EmbedQueryAsync("a", CancellationToken.None);
        Assert.Equal("EMBEDDING_TIMEOUT", timedOut.ErrorCode);

        // A cancellation by the caller (the page closed, or the loading cancelled) is not an Ollama error.
        using var cancelled = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Client(new SlowHandler(), TimeSpan.FromSeconds(30)).EmbedQueryAsync("a", cancelled.Token));
        using var cancelledLoading = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Client(new SlowHandler(), TimeSpan.FromSeconds(30)).EmbedDocumentsAsync(["a"], cancelledLoading.Token, TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public async Task EmbedDocuments_UsesTheTimeLimitItIsGiven()
    {
        // The background loading passes its own limit (SeedTimeout) instead of the request limit.
        var result = await Client(new SlowHandler(), TimeSpan.FromSeconds(30)).EmbedDocumentsAsync(["a"], CancellationToken.None, TimeSpan.FromMilliseconds(50));
        Assert.Equal("EMBEDDING_TIMEOUT", result.ErrorCode);
    }

    [Fact]
    public async Task Digest_IsTheOneTheModelListReports()
    {
        var handler = new FakeHybridOllama { CurrentDigest = new string('f', 64) };
        var result = await Client(handler).GetModelDigestAsync(CancellationToken.None);
        Assert.Equal((new string('f', 64), (string?)null), (result.Digest, result.ErrorCode));
    }

    [Fact]
    public async Task Query_And_Documents_GetTheirInstructionExactlyOnce_WithoutTruncation()
    {
        var handler = new FakeHybridOllama();
        var client = Client(handler);

        await client.EmbedQueryAsync("Which planet?", CancellationToken.None);
        await client.EmbedDocumentsAsync(["Passage."], CancellationToken.None);

        var query = handler.Requests[0].Body!.Value;
        Assert.Equal("task: search result | query: Which planet?", query.GetProperty("input")[0].GetString());
        Assert.False(query.GetProperty("truncate").GetBoolean());
        Assert.Equal("title: none | text: Passage.", handler.Requests[1].Body!.Value.GetProperty("input")[0].GetString());
    }
}
