using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Ollama;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace AiEngineeringLab.Tests.Integration.Features.HybridSearch.Endpoints;

/// <summary>
/// Endpoint tests that need no database and no Ollama: the database address points to a closed local port, and
/// Ollama is a test double. They run in the default test run and in CI.
/// </summary>
public sealed class HybridSearchEndpointsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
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
            services.AddHttpClient<IHybridSearchOllamaClient, HybridSearchOllamaClient>().ConfigurePrimaryHttpMessageHandler(() => new FakeHybridOllama());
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
