using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiEngineeringLab.Api.Features.VectorDatabase;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace AiEngineeringLab.Tests.Features.VectorDatabase;

/// <summary>
/// Endpoint tests that need no database and no Ollama: the database address points to a closed local port, and
/// Ollama is a test double. They run in the default test run and in CI.
/// </summary>
public sealed class VectorDatabaseEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Prefix = "/api/labs/vector-database/";

    // Nothing listens on port 1, so every connection attempt fails at once.
    private const string ClosedDatabase = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=2";

    private WebApplicationFactory<Program> App(FakeVectorOllama? ollama = null, string? corpusDirectory = null) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<VectorDatabaseOptions>(options =>
            {
                options.ConnectionString = ClosedDatabase;
                if (corpusDirectory is not null) options.CorpusDirectory = corpusDirectory;
            });
            services.AddHttpClient<VectorDatabaseOllamaClient>().ConfigurePrimaryHttpMessageHandler(() => ollama ?? new FakeVectorOllama());
        }));

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Post(HttpClient client, string path, object body)
    {
        using var response = await client.PostAsJsonAsync(Prefix + path, body);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (response.StatusCode, document.RootElement.Clone());
    }

    private static string[] Codes(JsonElement problem) =>
        [.. problem.GetProperty("errors").EnumerateArray().Select(error => error.GetProperty("code").GetString()!)];

    [Fact]
    public async Task Status_ReportsAnUnreachableDatabaseWithoutFailing()
    {
        using var client = App(corpusDirectory: CorpusFixture.Write(CorpusFixture.Lines(4))).CreateClient();

        var (status, body) = await Post(client, "status", new { });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.False(body.GetProperty("databaseReachable").GetBoolean());
        Assert.False(body.GetProperty("databasePrepared").GetBoolean());
        Assert.True(body.GetProperty("corpus").GetProperty("available").GetBoolean());
        Assert.Equal(4, body.GetProperty("corpus").GetProperty("count").GetInt32());
        Assert.Equal("title: none | text: {content}", body.GetProperty("embeddingProfile").GetString());
        Assert.False(body.TryGetProperty("userRecords", out _));
        // Only the sizes the corpus can fill are offered: none for 4 passages.
        Assert.Empty(body.GetProperty("targetSizes").EnumerateArray());
    }

    [Fact]
    public async Task Status_OffersTheSizesTheCorpusCanFill()
    {
        using var client = App(corpusDirectory: CorpusFixture.Write(CorpusFixture.Lines(100))).CreateClient();

        var (_, body) = await Post(client, "status", new { });

        Assert.Equal([100], body.GetProperty("targetSizes").EnumerateArray().Select(size => size.GetInt32()));
    }

    [Fact]
    public async Task Status_ReportsAMissingCorpus()
    {
        using var client = App(corpusDirectory: Path.Combine(Path.GetTempPath(), "lab004-missing-" + Guid.NewGuid())).CreateClient();

        var (_, body) = await Post(client, "status", new { });

        Assert.False(body.GetProperty("corpus").GetProperty("available").GetBoolean());
        Assert.Equal("CORPUS_MISSING", body.GetProperty("corpus").GetProperty("errorCode").GetString());
    }

    [Theory]
    [InlineData("seed/start")]
    [InlineData("setup")]
    [InlineData("search")]
    public async Task DatabaseOperations_ReturnDatabaseUnavailable(string path)
    {
        var ollama = new FakeVectorOllama();
        using var client = App(ollama).CreateClient();

        object request = path switch
        {
            "seed/start" => new { targetSize = 100 },
            "search" => new { text = "solar energy", k = 5, methods = new[] { "exact" } },
            _ => new { },
        };
        var (status, body) = await Post(client, path, request);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal(["DATABASE_UNAVAILABLE"], Codes(body));
        Assert.DoesNotContain("Port=1", body.GetRawText());
        // The search text is embedded only after the database checks.
        Assert.Empty(ollama.Requests);
    }

    [Theory]
    [InlineData("records/list")]
    [InlineData("records/get")]
    [InlineData("records/add")]
    [InlineData("indexes/build")]
    [InlineData("seed")]
    public async Task RemovedEndpoints_AreNotFound(string path)
    {
        using var client = App().CreateClient();
        using var response = await client.PostAsJsonAsync(Prefix + path, new { });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task InvalidRequests_AreRejectedBeforeAnyServiceIsCalled()
    {
        var ollama = new FakeVectorOllama();
        using var client = App(ollama).CreateClient();

        Assert.Equal(["TEXT_TOO_LONG"], Codes((await Post(client, "search", new { text = new string('x', 601), k = 5, methods = new[] { "exact" } })).Body));
        Assert.Equal(["TEXT_REQUIRED"], Codes((await Post(client, "search", new { k = 5, methods = new[] { "exact" } })).Body));
        Assert.Equal(["INVALID_TARGET_SIZE"], Codes((await Post(client, "seed/start", new { targetSize = 7 })).Body));
        var (status, body) = await Post(client, "search", new { text = "solar energy", k = 20, methods = new[] { "hnsw" }, efSearch = 19 });
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(["SEARCH_EFFORT_OUT_OF_RANGE"], Codes(body));
        Assert.Empty(ollama.Requests);
    }

    [Fact]
    public async Task MalformedJson_IsTheSharedInvalidRequest()
    {
        using var client = App().CreateClient();
        using var response = await client.PostAsync(Prefix + "search", new StringContent("{", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("INVALID_REQUEST", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ASecondOperation_IsBusyWhileOneRuns()
    {
        var app = App();
        using var client = app.CreateClient();
        using var lease = app.Services.GetRequiredService<OperationGate>().TryEnter();
        Assert.NotNull(lease);

        var (status, body) = await Post(client, "seed/start", new { targetSize = 100 });

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal(["OPERATION_BUSY"], Codes(body));
        // Reading the status or the loading progress, or asking to cancel, is not an operation and still works.
        Assert.Equal(HttpStatusCode.OK, (await Post(client, "status", new { })).Status);
        Assert.Equal(HttpStatusCode.OK, (await Post(client, "seed/progress", new { })).Status);
        Assert.Equal(HttpStatusCode.OK, (await Post(client, "seed/cancel", new { })).Status);
    }

    [Fact]
    public async Task SeedProgress_IsIdleUntilALoadingStarts_AndAFailedStartReleasesTheGate()
    {
        var app = App(corpusDirectory: CorpusFixture.Write(CorpusFixture.Lines(100)));
        using var client = app.CreateClient();

        var (status, progress) = await Post(client, "seed/progress", new { });
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.False(progress.GetProperty("running").GetBoolean());
        Assert.Equal(JsonValueKind.Null, progress.GetProperty("phase").ValueKind);
        Assert.Equal(JsonValueKind.Null, progress.GetProperty("error").ValueKind);
        // Cancelling when nothing runs changes nothing.
        Assert.False((await Post(client, "seed/cancel", new { })).Body.GetProperty("cancelRequested").GetBoolean());
        // The status carries the same state, so a page opened during a loading can follow it.
        Assert.False((await Post(client, "status", new { })).Body.GetProperty("seed").GetProperty("running").GetBoolean());

        // A start refused by its checks does not keep the gate: the next start is refused for the same reason.
        Assert.Equal(["DATABASE_UNAVAILABLE"], Codes((await Post(client, "seed/start", new { targetSize = 100 })).Body));
        Assert.Equal(["DATABASE_UNAVAILABLE"], Codes((await Post(client, "seed/start", new { targetSize = 100 })).Body));
        Assert.NotNull(app.Services.GetRequiredService<OperationGate>().TryEnter());
    }

    [Fact]
    public void Gate_IsReleasedWhenTheLeaseIsDisposed()
    {
        var gate = new OperationGate();
        var first = gate.TryEnter();
        Assert.NotNull(first);
        Assert.Null(gate.TryEnter());
        first.Dispose();
        first.Dispose();
        using var second = gate.TryEnter();
        Assert.NotNull(second);
        Assert.Null(gate.TryEnter());
    }

    [Fact]
    public void DatabaseErrors_AreClassifiedWithoutMessages()
    {
        Assert.Equal("DATABASE_UNAVAILABLE", DatabaseErrors.Classify(new Npgsql.NpgsqlException("x", new System.Net.Sockets.SocketException())));
        Assert.Equal("DATABASE_TIMEOUT", DatabaseErrors.Classify(new Npgsql.NpgsqlException("x", new TimeoutException())));
        Assert.Null(DatabaseErrors.Classify(new InvalidOperationException("not a database error")));
    }
}
