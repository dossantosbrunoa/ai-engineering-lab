using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiEngineeringLab.Api.Features.HybridSearch.Application;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Ollama;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AiEngineeringLab.Tests.Integration.Features.HybridSearch;

/// <summary>
/// End-to-end tests of the slice against a real PostgreSQL with pgvector, skipped unless AI_LAB_POSTGRES_URL is set
/// (see <see cref="PostgresFactAttribute"/>). Each test creates and drops its own temporary database, so the learner's
/// lab data is never touched. Ollama is a test double with invented vectors: these tests check storage, SQL, the
/// fusion and the measures, never the meaning of embeddings. Never run in CI.
/// </summary>
[Trait("Category", "Postgres")]
public sealed class HybridSearchPostgresTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private const string Prefix = "/api/labs/hybrid-search/";
    private readonly string databaseName = "ai_lab_test_" + Guid.NewGuid().ToString("N")[..12];
    private string? connectionString;

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable(PostgresFactAttribute.Variable);
        if (string.IsNullOrWhiteSpace(server)) return;
        await using (var connection = new NpgsqlConnection(server))
        {
            await connection.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE {databaseName}", connection);
            await create.ExecuteNonQueryAsync();
        }

        connectionString = new NpgsqlConnectionStringBuilder(server) { Database = databaseName }.ConnectionString;
    }

    public async Task DisposeAsync()
    {
        if (connectionString is null) return;
        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(Environment.GetEnvironmentVariable(PostgresFactAttribute.Variable));
        await connection.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS {databaseName} WITH (FORCE)", connection);
        await drop.ExecuteNonQueryAsync();
    }

    private WebApplicationFactory<Program> App(FakeHybridOllama ollama, string corpusDirectory) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<HybridSearchOptions>(options =>
            {
                options.ConnectionString = connectionString!;
                options.CorpusDirectory = corpusDirectory;
                options.SeedBatchSize = 8;
            });
            services.PostConfigure<AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.VectorSearchOptions>(options => options.ConnectionString = connectionString!);
            services.AddHttpClient<IHybridSearchOllamaClient, HybridSearchOllamaClient>().ConfigurePrimaryHttpMessageHandler(() => ollama);
        }));

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Post(HttpClient client, string path, object body)
    {
        using var response = await client.PostAsJsonAsync(path, body);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (response.StatusCode, document.RootElement.Clone());
    }

    private static async Task<JsonElement> Ok(HttpClient client, string path, object body)
    {
        var (status, json) = await Post(client, Prefix + path, body);
        Assert.True(status == HttpStatusCode.OK, $"{path}: {status} {json}");
        return json;
    }

    private static async Task Load(WebApplicationFactory<Program> app, HttpClient client)
    {
        Assert.True((await Ok(client, "seed/start", new { })).GetProperty("running").GetBoolean());
        await app.Services.GetRequiredService<SeedJob>().Completion.WaitAsync(TimeSpan.FromMinutes(2));
    }

    /// <summary>The error code and parameters of a failed request, after checking its HTTP status.</summary>
    private static async Task<(string? Code, JsonElement Parameters)> Error(HttpClient client, string path, object body, HttpStatusCode expected)
    {
        var (status, json) = await Post(client, Prefix + path, body);
        Assert.True(status == expected, $"{path}: {status} {json}");
        var error = json.GetProperty("errors")[0];
        return (error.GetProperty("code").GetString(), error.TryGetProperty("parameters", out var parameters) ? parameters : default);
    }

    private async Task<string?> Scalar(string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToString(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>24 passages written for the tests; passage 7 is the only one with "comet".</summary>
    private static string[] Lines() =>
    [
        .. Enumerable.Range(1, 24).Select(i => HybridCorpusFixture.Line(
            $"{(i % 2 == 1 ? "en" : "pt")}:{i}:0:f{i}", i % 2 == 1 ? "en" : "pt",
            i == 7 ? "A comet passes the planet every year." : $"Fixture passage number {i} about planets written for tests.")),
    ];

    private static string ExamplesFor(string[] lines) => JsonSerializer.Serialize(new Dictionary<string, object>
    {
        ["corpus_sha256"] = HybridCorpusFixture.Sha(string.Join('\n', lines) + "\n"),
        ["examples"] = new[]
        {
            new Dictionary<string, object>
            {
                ["id"] = "t1", ["text"] = "comet", ["language"] = "en", ["category"] = "exact",
                ["judgments"] = new[] { new Dictionary<string, object> { ["source_id"] = "en:7:0:f7", ["grade"] = 2 } },
            },
        },
    });

    [PostgresFact]
    public async Task Migrations_InEitherOrder_KeepBothHistories_AndResetTouchesOnlyThisLab()
    {
        var lines = Lines();
        using var app = App(new FakeHybridOllama(), HybridCorpusFixture.Write(lines));
        using var client = app.CreateClient();

        // LAB-005 first, then LAB-004.
        Assert.True((await Ok(client, "setup", new { })).GetProperty("databasePrepared").GetBoolean());
        var (status, _) = await Post(client, "/api/labs/vector-search/setup", new { });
        Assert.Equal(HttpStatusCode.OK, status);

        Assert.Equal("1", await Scalar("""SELECT count(*) FROM hybrid_search."__EFMigrationsHistory" WHERE "MigrationId" LIKE '%InitialHybridSearch'"""));
        Assert.Equal("1", await Scalar("""SELECT count(*) FROM public."__EFMigrationsHistory" WHERE "MigrationId" LIKE '%InitialVectorSearch'"""));
        Assert.Equal("0", await Scalar("""SELECT count(*) FROM public."__EFMigrationsHistory" WHERE "MigrationId" LIKE '%Hybrid%'"""));

        // Reset of this lab only (README): LAB-004's table stays.
        await Scalar("DROP SCHEMA hybrid_search CASCADE");
        Assert.Equal("vector_records", await Scalar("SELECT to_regclass('public.vector_records')::text"));
        Assert.False((await Ok(client, "status", new { })).GetProperty("databasePrepared").GetBoolean());

        // Preparing again, now after LAB-004, works the same.
        Assert.True((await Ok(client, "setup", new { })).GetProperty("databasePrepared").GetBoolean());
        Assert.Equal("1", await Scalar("""SELECT count(*) FROM hybrid_search."__EFMigrationsHistory" """));
    }

    [PostgresFact]
    public async Task LoadAndSearch_RunTheThreeMethods_AndMeasureAJudgedExample_EvenWithoutTheCorpusFiles()
    {
        var lines = Lines();
        var directory = HybridCorpusFixture.Write(lines, ExamplesFor(lines));
        var ollama = new FakeHybridOllama();
        using var app = App(ollama, directory);
        using var client = app.CreateClient();
        await Ok(client, "setup", new { });

        var (incomplete, incompleteParameters) = await Error(client, "search", new { text = "comet", k = 5 }, HttpStatusCode.Conflict);
        Assert.Equal("COLLECTION_INCOMPLETE", incomplete);
        Assert.Equal(0, incompleteParameters.GetProperty("stored").GetInt32());
        Assert.Equal(24, incompleteParameters.GetProperty("expected").GetInt32());
        await Load(app, client);

        var status = await Ok(client, "status", new { });
        Assert.Equal(24, status.GetProperty("collection").GetProperty("storedCount").GetInt32());
        Assert.Equal(24, status.GetProperty("collection").GetProperty("expectedCount").GetInt32());
        Assert.Equal("t1", status.GetProperty("examples")[0].GetProperty("id").GetString());
        Assert.Equal("2025-01-01T00:00:00Z", await Scalar("SELECT DISTINCT dataset_snapshot FROM hybrid_search.passages"));
        Assert.Equal("707", await Scalar("SELECT dataset_revision FROM hybrid_search.passages WHERE source_id = 'en:7:0:f7'"));

        // The search keeps working once the corpus files are gone; the example file stays.
        File.Delete(Path.Combine(directory, "corpus.jsonl"));
        File.Delete(Path.Combine(directory, "manifest.json"));
        var result = await Ok(client, "search", new { text = "comet", k = 5 });

        var lexical = result.GetProperty("lexical").GetProperty("results");
        Assert.Equal("en:7:0:f7", Assert.Single(lexical.EnumerateArray()).GetProperty("sourceId").GetString());
        Assert.Equal(5, result.GetProperty("vector").GetProperty("results").GetArrayLength());
        Assert.Equal(5, result.GetProperty("hybrid").GetProperty("results").GetArrayLength());

        // Exact vector search: the distances equal an independent cosine distance of the invented vectors.
        var query = FakeHybridOllama.VectorFor("task: search result | query: comet");
        foreach (var item in result.GetProperty("vector").GetProperty("results").EnumerateArray())
        {
            var number = int.Parse(item.GetProperty("sourceId").GetString()!.Split(':')[1]);
            var text = number == 7 ? "A comet passes the planet every year." : $"Fixture passage number {number} about planets written for tests.";
            var passage = FakeHybridOllama.VectorFor("title: none | text: " + text);
            var dot = query.Zip(passage).Sum(pair => (double)pair.First * pair.Second);
            var cosine = dot / (Math.Sqrt(query.Sum(v => (double)v * v)) * Math.Sqrt(passage.Sum(v => (double)v * v)));
            Assert.Equal(1 - cosine, item.GetProperty("distance").GetDouble(), 1e-5);
        }

        // The judged passage is first in the lexical list, so the lexical measures are exact.
        var measures = result.GetProperty("evaluation").GetProperty("measures");
        Assert.Equal("lexical", measures[0].GetProperty("method").GetString());
        Assert.Equal(0.2, measures[0].GetProperty("precision").GetDouble(), 1e-12);
        Assert.Equal(1, measures[0].GetProperty("recall").GetDouble());
        Assert.Equal(1, measures[0].GetProperty("reciprocalRank").GetDouble());
        // An edited example text gets no measures.
        Assert.False((await Ok(client, "search", new { text = "comet ", k = 5 })).TryGetProperty("evaluation", out var none) && none.ValueKind != JsonValueKind.Null);
    }

    [PostgresFact]
    public async Task ACancelledLoading_KeepsItsBatches_AndContinuesWithoutDuplicates()
    {
        var lines = Lines();
        var release = new TaskCompletionSource();
        var ollama = new FakeHybridOllama
        {
            // The second batch waits until the test cancels the loading.
            BeforeEmbed = (call, token) => call == 2 ? release.Task.WaitAsync(token) : Task.CompletedTask,
        };
        var directory = HybridCorpusFixture.Write(lines);
        using var app = App(ollama, directory);
        using var client = app.CreateClient();
        await Ok(client, "setup", new { });

        await Ok(client, "seed/start", new { });
        var job = app.Services.GetRequiredService<SeedJob>();
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (job.Progress.Committed < 8 && DateTime.UtcNow < deadline) await Task.Delay(50);

        // While a batch is being written, every gated request is refused at once, so none reads a half-written collection.
        Assert.Equal("OPERATION_BUSY", (await Error(client, "search", new { text = "comet", k = 5 }, HttpStatusCode.Conflict)).Code);
        Assert.Equal("OPERATION_BUSY", (await Error(client, "setup", new { }, HttpStatusCode.Conflict)).Code);
        Assert.Equal("OPERATION_BUSY", (await Error(client, "seed/start", new { }, HttpStatusCode.Conflict)).Code);
        // Status and progress are not gated.
        await Ok(client, "status", new { });
        Assert.True((await Ok(client, "seed/cancel", new { })).GetProperty("cancelRequested").GetBoolean());
        await job.Completion.WaitAsync(TimeSpan.FromMinutes(1));
        Assert.Equal("8", await Scalar("SELECT count(*) FROM hybrid_search.passages"));

        release.SetResult();
        await Load(app, client);
        Assert.Equal("24", await Scalar("SELECT count(*) FROM hybrid_search.passages"));
        Assert.Equal("24", await Scalar("SELECT count(DISTINCT source_id) FROM hybrid_search.passages"));
    }

    [PostgresFact]
    public async Task AChangedModel_OrAnotherCorpus_IsRefused_AndTheStoredVectorsAreNotMixed()
    {
        var lines = Lines();
        var ollama = new FakeHybridOllama();
        using var app = App(ollama, HybridCorpusFixture.Write(lines));
        using var client = app.CreateClient();
        await Ok(client, "setup", new { });
        await Load(app, client);

        // The model was pulled again with another digest: the search and a new loading are refused, with the first 12
        // characters of both digests.
        var otherDigest = new string('f', 64);
        ollama.CurrentDigest = otherDigest;
        var (code, parameters) = await Error(client, "search", new { text = "comet", k = 5 }, HttpStatusCode.Conflict);
        Assert.Equal("EMBEDDING_MODEL_CHANGED", code);
        Assert.Equal(FakeHybridOllama.Digest[..12], parameters.GetProperty("storedDigest").GetString());
        Assert.Equal(otherDigest[..12], parameters.GetProperty("currentDigest").GetString());
        Assert.Equal("EMBEDDING_MODEL_CHANGED", (await Error(client, "seed/start", new { }, HttpStatusCode.Conflict)).Code);
        Assert.Equal("24", await Scalar("SELECT count(*) FROM hybrid_search.passages"));

        // Another corpus on the same database: the status reports it at once, and the loading is refused before
        // anything is written. The status of the first corpus reports no mismatch.
        Assert.False((await Ok(client, "status", new { })).GetProperty("storedCorpusMismatch").GetBoolean());
        string[] otherLines = [.. lines.Take(23), HybridCorpusFixture.Line("en:99:0:f99", "en", "A passage that the first corpus does not have.")];
        using var otherApp = App(new FakeHybridOllama(), HybridCorpusFixture.Write(otherLines));
        using var otherClient = otherApp.CreateClient();
        Assert.True((await Ok(otherClient, "status", new { })).GetProperty("storedCorpusMismatch").GetBoolean());
        Assert.Equal("CORPUS_MISMATCH", (await Error(otherClient, "seed/start", new { }, HttpStatusCode.Conflict)).Code);
        Assert.Equal("0", await Scalar("SELECT count(*) FROM hybrid_search.passages WHERE source_id = 'en:99:0:f99'"));

        // A stored row from another corpus: the search reports the mismatch, not "24 of 24 loaded".
        ollama.CurrentDigest = FakeHybridOllama.Digest;
        await Scalar("UPDATE hybrid_search.passages SET corpus_sha256 = repeat('e', 64) WHERE source_id = 'en:1:0:f1'");
        Assert.Equal("CORPUS_MISMATCH", (await Error(client, "search", new { text = "comet", k = 5 }, HttpStatusCode.Conflict)).Code);
    }

    [PostgresFact]
    public async Task StoredPassagesWithoutTheCollectionRow_AreReportedAsAMismatch()
    {
        var lines = Lines();
        using var app = App(new FakeHybridOllama(), HybridCorpusFixture.Write(lines));
        using var client = app.CreateClient();
        await Ok(client, "setup", new { });
        await Load(app, client);

        // The collection row is deleted by hand: the stored passages can no longer be checked against it.
        await Scalar("DELETE FROM hybrid_search.collection");
        Assert.True((await Ok(client, "status", new { })).GetProperty("storedCorpusMismatch").GetBoolean());
        Assert.Equal("CORPUS_MISMATCH", (await Error(client, "search", new { text = "comet", k = 5 }, HttpStatusCode.Conflict)).Code);
        Assert.Equal("CORPUS_MISMATCH", (await Error(client, "seed/start", new { }, HttpStatusCode.Conflict)).Code);
        Assert.Equal("0", await Scalar("SELECT count(*) FROM hybrid_search.collection"));
    }

    [PostgresFact]
    public async Task ASearchBeforeAnyLoading_WithAnInvalidCorpus_ReportsItsReason()
    {
        var directory = HybridCorpusFixture.Write(Lines());
        File.AppendAllText(Path.Combine(directory, "corpus.jsonl"), "\n");
        using var app = App(new FakeHybridOllama(), directory);
        using var client = app.CreateClient();
        await Ok(client, "setup", new { });

        var (code, parameters) = await Error(client, "search", new { text = "comet", k = 5 }, HttpStatusCode.Conflict);
        Assert.Equal("CORPUS_INVALID", code);
        Assert.Equal("checksum", parameters.GetProperty("reason").GetString());
    }

    [PostgresFact]
    public async Task ASearchBeforeAnyLoading_WithoutTheCorpusFiles_ReportsTheMissingCorpus()
    {
        using var app = App(new FakeHybridOllama(), Directory.CreateTempSubdirectory("lab005-empty-").FullName);
        using var client = app.CreateClient();
        await Ok(client, "setup", new { });

        Assert.Equal("CORPUS_MISSING", (await Error(client, "search", new { text = "comet", k = 5 }, HttpStatusCode.Conflict)).Code);
    }
}
