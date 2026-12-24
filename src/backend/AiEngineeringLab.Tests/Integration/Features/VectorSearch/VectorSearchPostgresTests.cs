using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiEngineeringLab.Api.Features.VectorSearch.Application;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Endpoints;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Ollama;
using AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AiEngineeringLab.Tests.Integration.Features.VectorSearch;

/// <summary>
/// End-to-end tests of the slice against a real PostgreSQL and pgvector. Ollama is replaced by a test double whose
/// vectors are invented from the text: they check storage, SQL, plans and metrics, never the meaning of embeddings,
/// and they are never shown as learner results.
/// </summary>
[Trait("Category", "Postgres")]
public sealed class VectorSearchPostgresTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private const string Prefix = "/api/labs/vector-search/";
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

    private WebApplicationFactory<Program> App(FakeVectorOllama ollama, string corpusDirectory) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<VectorSearchOptions>(options =>
            {
                options.ConnectionString = connectionString!;
                options.CorpusDirectory = corpusDirectory;
                options.SeedBatchSize = 40;
            });
            services.AddHttpClient<IVectorSearchOllamaClient, VectorSearchOllamaClient>().ConfigurePrimaryHttpMessageHandler(() => ollama);
        }));

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Post(HttpClient client, string path, object body)
    {
        using var response = await client.PostAsJsonAsync(Prefix + path, body);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (response.StatusCode, document.RootElement.Clone());
    }

    private static async Task<JsonElement> Ok(HttpClient client, string path, object body)
    {
        var (status, json) = await Post(client, path, body);
        Assert.True(status == HttpStatusCode.OK, $"{path}: {status} {json}");
        return json;
    }

    /// <summary>Starts the background loading, waits for its end and returns its final progress.</summary>
    private static async Task<JsonElement> Load(WebApplicationFactory<Program> app, HttpClient client, object? body = null)
    {
        var started = await Ok(client, "seed/start", body ?? new { });
        Assert.True(started.GetProperty("running").GetBoolean());
        await app.Services.GetRequiredService<SeedJob>().Completion.WaitAsync(TimeSpan.FromMinutes(2));
        var progress = await Ok(client, "seed/progress", new { });
        Assert.False(progress.GetProperty("running").GetBoolean());
        return progress;
    }

    private static int[] EmbedBatchSizes(FakeVectorOllama ollama) =>
        [.. ollama.Requests.Where(request => request.Path == "/api/embed").Select(request => request.Body!.Value.GetProperty("input").GetArrayLength())];

    private static string Code(JsonElement problem) =>
        Assert.Single(problem.GetProperty("errors").EnumerateArray().ToList()).GetProperty("code").GetString()!;

    private async Task<string> Scalar(string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToString(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture)!;
    }

    /// <summary>Every stored vector, read with SQL (the API does not return vectors).</summary>
    private async Task<Dictionary<long, float[]>> StoredVectors()
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT id, embedding_hnsw::text FROM vector_records", connection);
        await using var reader = await command.ExecuteReaderAsync();
        var vectors = new Dictionary<long, float[]>();
        while (await reader.ReadAsync())
        {
            vectors[reader.GetInt64(0)] = [.. reader.GetString(1).Trim('[', ']').Split(',')
                .Select(value => float.Parse(value, System.Globalization.CultureInfo.InvariantCulture))];
        }

        return vectors;
    }

    private static double CosineDistance(float[] a, float[] b)
    {
        double dot = 0, na = 0, nb = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += (double)a[i] * b[i];
            na += (double)a[i] * a[i];
            nb += (double)b[i] * b[i];
        }

        return 1 - dot / (Math.Sqrt(na) * Math.Sqrt(nb));
    }

    [PostgresFact]
    public async Task FullScenario_PrepareLoadBuildIndexesAndSearch()
    {
        var corpusLines = CorpusFixture.Lines(100);
        var corpusDirectory = CorpusFixture.Write(corpusLines);
        var ollama = new FakeVectorOllama();
        using var app = App(ollama, corpusDirectory);
        using var client = app.CreateClient();

        // Before preparation, data operations say so.
        Assert.Equal("DATABASE_NOT_PREPARED", Code((await Post(client, "seed/start", new { })).Body));

        var prepared = await Ok(client, "setup", new { });
        Assert.True(prepared.GetProperty("databasePrepared").GetBoolean());
        Assert.False(string.IsNullOrEmpty(prepared.GetProperty("pgvectorVersion").GetString()));

        // The background loading embeds in batches of 40 (40, 40, 20), then builds both indexes.
        const string text = "Fixture passage number 1 written for tests.";
        var loaded = await Load(app, client);
        Assert.Equal((100, 100), (loaded.GetProperty("committed").GetInt32(), loaded.GetProperty("targetSize").GetInt32()));
        Assert.Equal((JsonValueKind.Null, JsonValueKind.Null, JsonValueKind.Null), (
            loaded.GetProperty("phase").ValueKind, loaded.GetProperty("indexBuilding").ValueKind, loaded.GetProperty("error").ValueKind));
        Assert.Equal([40, 40, 20], EmbedBatchSizes(ollama));
        var indexes = (await Ok(client, "status", new { })).GetProperty("indexes").EnumerateArray().ToDictionary(index => index.GetProperty("method").GetString()!);
        Assert.True(indexes["hnsw"].GetProperty("ready").GetBoolean());
        Assert.Equal((16, 64), (indexes["hnsw"].GetProperty("m").GetInt32(), indexes["hnsw"].GetProperty("efConstruction").GetInt32()));
        Assert.Equal((4, 100), (indexes["ivfflat"].GetProperty("lists").GetInt32(), indexes["ivfflat"].GetProperty("recordCountAtBuild").GetInt32()));
        Assert.True(indexes["ivfflat"].GetProperty("sizeBytes").GetInt64() > 0);

        // Loading again embeds nothing and keeps the indexes that are ready.
        var builtAt = await Scalar("SELECT string_agg(built_at::text, ',' ORDER BY method) FROM vector_index_builds");
        // A body from an earlier version, with a size, is accepted: unknown fields are ignored, and every passage counts.
        var again = await Load(app, client, new { targetSize = 10000 });
        Assert.Equal(100, again.GetProperty("committed").GetInt32());
        Assert.Equal(3, EmbedBatchSizes(ollama).Length);
        Assert.Equal(builtAt, await Scalar("SELECT string_agg(built_at::text, ',' ORDER BY method) FROM vector_index_builds"));
        Assert.Equal("100", await Scalar("SELECT count(*) FROM vector_records"));
        Assert.Equal("0", await Scalar("SELECT count(*) FROM vector_records WHERE embedding_hnsw <> embedding_ivfflat"));

        // The database refuses two different vectors in one record.
        await Assert.ThrowsAsync<PostgresException>(() =>
            Scalar("UPDATE vector_records SET embedding_ivfflat = (SELECT embedding_hnsw FROM vector_records WHERE id = 2) WHERE id = 1"));

        // Passages are stored with the document prefix; the vectors read back are the ones Ollama returned.
        var vectors = await StoredVectors();
        Assert.Equal(FakeVectorOllama.VectorFor("title: none | text: Fixture passage number 1 written for tests."), vectors[1]);

        Assert.DoesNotContain(ollama.Requests, request => request.Body?.GetProperty("input")[0].GetString()?.StartsWith("task:") == true);

        var search = await Ok(client, "search", new { text, k = 10, methods = new[] { "exact", "hnsw", "ivfflat" }, efSearch = 40, probes = 4 });
        var methods = search.GetProperty("methods").EnumerateArray().ToDictionary(method => method.GetProperty("method").GetString()!);
        Assert.Equal(100, search.GetProperty("records").GetInt32());
        Assert.Equal("task: search result | query: {content}", search.GetProperty("queryProfile").GetString());
        // The search text is embedded once, with the query prefix, and never stored.
        Assert.Single(ollama.Requests, request => request.Body?.GetProperty("input")[0].GetString() == "task: search result | query: " + text);
        Assert.Equal("100", await Scalar("SELECT count(*) FROM vector_records"));

        // Exact search agrees with an independent cosine calculation over all stored vectors.
        var queryVector = FakeVectorOllama.VectorFor("task: search result | query: " + text);
        var expected = vectors.Select(pair => (pair.Key, Distance: CosineDistance(queryVector, pair.Value)))
            .OrderBy(pair => pair.Distance).ThenBy(pair => pair.Key).Take(10).ToList();
        var exact = methods["exact"];
        Assert.Equal("sequentialScan", exact.GetProperty("methodUsed").GetString());
        var exactResults = exact.GetProperty("results").EnumerateArray().ToList();
        Assert.Equal(expected.Select(pair => pair.Key), exactResults.Select(result => result.GetProperty("id").GetInt64()));
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.Equal(expected[i].Distance, exactResults[i].GetProperty("distance").GetDouble(), 1e-5);
        }

        Assert.Equal(5, exact.GetProperty("timedRunsMilliseconds").GetArrayLength());

        // Attribution metadata goes from the corpus file to the API response unchanged.
        var source = exactResults[0].GetProperty("source");
        var sourceId = source.GetProperty("sourceId").GetString()!;
        Assert.Equal(("Fixture " + sourceId, "https://example.org/" + sourceId, sourceId[..2]), (
            source.GetProperty("title").GetString(), source.GetProperty("sourceUrl").GetString(), source.GetProperty("language").GetString()));
        Assert.Equal("0123456789abcdef0123456789abcdef01234567", source.GetProperty("datasetRevision").GetString());
        Assert.True(exactResults[0].GetProperty("textStart").GetString()!.Length <= Neighbor.TextStartLength);

        // Both indexes are used when requested; with probes = lists, IVFFlat checks every list and finds every neighbor.
        Assert.Equal(("hnswIndex", true), (methods["hnsw"].GetProperty("methodUsed").GetString(), methods["hnsw"].GetProperty("planMatches").GetBoolean()));
        Assert.Equal(("ivfflatIndex", true), (methods["ivfflat"].GetProperty("methodUsed").GetString(), methods["ivfflat"].GetProperty("planMatches").GetBoolean()));
        Assert.Equal(1.0, methods["ivfflat"].GetProperty("recall").GetDouble());
        Assert.Equal(JsonValueKind.Null, exact.GetProperty("recall").ValueKind);

        // SET LOCAL ends with the transaction: a connection from the app's own pool is back to the defaults.
        var dataSource = app.Services.GetRequiredService<VectorSearchDataSource>().DataSource;
        await using (var show = dataSource.CreateCommand("SELECT current_setting('enable_seqscan') || ',' || current_setting('enable_indexscan')"))
        {
            Assert.Equal("on,on", (string?)await show.ExecuteScalarAsync());
        }

        // A missing index, or one built with other settings by an earlier version, is built again by the next loading;
        // an index that is ready is kept.
        await Scalar("DROP INDEX vector_records_embedding_hnsw_idx");
        await Scalar("UPDATE vector_index_builds SET lists = 8 WHERE method = 'ivfflat'");
        Assert.All((await Ok(client, "status", new { })).GetProperty("indexes").EnumerateArray(), index => Assert.False(index.GetProperty("ready").GetBoolean()));
        await Load(app, client);
        var rebuilt = (await Ok(client, "status", new { })).GetProperty("indexes").EnumerateArray().ToList();
        Assert.All(rebuilt, index => Assert.True(index.GetProperty("ready").GetBoolean()));
        Assert.Equal(4, rebuilt.Single(index => index.GetProperty("method").GetString() == "ivfflat").GetProperty("lists").GetInt32());
        Assert.Equal("0", await Scalar("SELECT count(*) FROM vector_index_builds WHERE lists = 8"));

        // A search cannot visit more lists than the index has.
        var (status, tooMany) = await Post(client, "search", new { text, k = 5, methods = new[] { "ivfflat" }, probes = 5 });
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("PROBES_OUT_OF_RANGE", Code(tooMany));

        // Without a reference to filter out, a search effort equal to K returns K neighbors.
        var effortK = await Ok(client, "search", new { text, k = 20, methods = new[] { "hnsw" }, efSearch = 20 });
        Assert.Equal(20, effortK.GetProperty("methods")[0].GetProperty("results").GetArrayLength());

        // A different model digest is refused, so vectors from two models are never mixed.
        var otherModel = new FakeVectorOllama((path, body) => path == "/api/tags"
            ? FakeVectorOllama.Json(new { models = new[] { new { name = FakeVectorOllama.Model, model = FakeVectorOllama.Model, digest = new string('f', 64) } } })
            : FakeVectorOllama.Default(path, body));
        using var otherClient = App(otherModel, corpusDirectory).CreateClient();
        Assert.Equal("EMBEDDING_MODEL_CHANGED", Code((await Post(otherClient, "search", new { text = "Another text.", k = 5, methods = new[] { "exact" } })).Body));

        // The status of the current corpus reports no mismatch.
        Assert.False((await Ok(client, "status", new { })).GetProperty("storedCorpusMismatch").GetBoolean());

        // A different corpus is reported by the status at once, before any loading, and refused by seed/start. Its 99
        // passages with the same IDs do not count as stored, because they were loaded from another corpus.
        using var otherCorpus = App(new FakeVectorOllama(), CorpusFixture.Write(CorpusFixture.Lines(100)[..99].Append(CorpusFixture.Line("pt:100:x", "pt", "Changed fixture.")).ToArray())).CreateClient();
        var otherStatus = await Ok(otherCorpus, "status", new { });
        Assert.True(otherStatus.GetProperty("storedCorpusMismatch").GetBoolean());
        Assert.Equal((100, 0), (otherStatus.GetProperty("seedRecords").GetInt32(), otherStatus.GetProperty("seedRecordsInTarget").GetInt32()));
        Assert.Equal("CORPUS_MISMATCH", Code((await Post(otherCorpus, "seed/start", new { })).Body));
    }

    /// <summary>Ollama's role, where every embedding call waits until it is cancelled.</summary>
    private sealed class BlockingOllama : HttpMessageHandler
    {
        public TaskCompletionSource Embedding { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath != "/api/embed") return FakeVectorOllama.Default(request.RequestUri.AbsolutePath, null);
            Embedding.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        }
    }

    [PostgresFact]
    public async Task Loading_KeepsCommittedBatches_StopsOnAnError_AndCanBeCancelled()
    {
        var corpusDirectory = CorpusFixture.Write(CorpusFixture.Lines(100));

        // The second batch fails: the first stays stored and the error stops the loading.
        var calls = 0;
        var failing = new FakeVectorOllama((path, body) => path == "/api/embed" && ++calls == 2
            ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
            : FakeVectorOllama.Default(path, body));
        using var failingApp = App(failing, corpusDirectory);
        using var failingClient = failingApp.CreateClient();
        await Ok(failingClient, "setup", new { });
        var stopped = await Load(failingApp, failingClient);
        Assert.Equal(40, stopped.GetProperty("committed").GetInt32());
        Assert.Equal("EMBEDDING_FAILED", stopped.GetProperty("error").GetProperty("code").GetString());
        Assert.Equal("40", await Scalar("SELECT count(*) FROM vector_records"));
        Assert.All((await Ok(failingClient, "status", new { })).GetProperty("indexes").EnumerateArray(), index => Assert.False(index.GetProperty("ready").GetBoolean()));

        // A cancelled loading stores nothing more and leaves no error; the gate is free again afterwards.
        var blocking = new BlockingOllama();
        using var cancelApp = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<VectorSearchOptions>(options =>
            {
                options.ConnectionString = connectionString!;
                options.CorpusDirectory = corpusDirectory;
                options.SeedBatchSize = 40;
            });
            services.AddHttpClient<IVectorSearchOllamaClient, VectorSearchOllamaClient>().ConfigurePrimaryHttpMessageHandler(() => blocking);
        }));
        using var cancelClient = cancelApp.CreateClient();
        var started = await Ok(cancelClient, "seed/start", new { });
        Assert.Equal(("embedding", 40), (started.GetProperty("phase").GetString(), started.GetProperty("committed").GetInt32()));
        await blocking.Embedding.Task.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal("OPERATION_BUSY", Code((await Post(cancelClient, "search", new { text = "x", k = 5, methods = new[] { "exact" } })).Body));
        Assert.True((await Ok(cancelClient, "seed/cancel", new { })).GetProperty("cancelRequested").GetBoolean());
        await cancelApp.Services.GetRequiredService<SeedJob>().Completion.WaitAsync(TimeSpan.FromSeconds(30));
        var cancelled = await Ok(cancelClient, "seed/progress", new { });
        Assert.Equal((false, 40), (cancelled.GetProperty("running").GetBoolean(), cancelled.GetProperty("committed").GetInt32()));
        Assert.Equal(JsonValueKind.Null, cancelled.GetProperty("error").ValueKind);
        Assert.Equal("40", await Scalar("SELECT count(*) FROM vector_records"));
        using (var lease = cancelApp.Services.GetRequiredService<OperationGate>().TryEnter()) Assert.NotNull(lease);

        // Loading again continues from the stored passages: only the 60 missing ones are embedded.
        var ollama = new FakeVectorOllama();
        using var app = App(ollama, corpusDirectory);
        using var client = app.CreateClient();
        Assert.Equal(100, (await Load(app, client)).GetProperty("committed").GetInt32());
        Assert.Equal([40, 20], EmbedBatchSizes(ollama));
        Assert.All((await Ok(client, "status", new { })).GetProperty("indexes").EnumerateArray(), index => Assert.True(index.GetProperty("ready").GetBoolean()));
    }

    [PostgresFact]
    public async Task AFailedFirstBatchStoresNothing_AndALoadedCollectionStaysComplete_WithoutTheCorpus()
    {
        var corpusDirectory = CorpusFixture.Write(CorpusFixture.Lines(100));

        // The first batch fails: nothing is stored and no index is built.
        var failing = new FakeVectorOllama((path, body) => path == "/api/embed"
            ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
            : FakeVectorOllama.Default(path, body));
        using var failingApp = App(failing, corpusDirectory);
        using var failingClient = failingApp.CreateClient();
        await Ok(failingClient, "setup", new { });
        var stopped = await Load(failingApp, failingClient);
        Assert.Equal(("EMBEDDING_FAILED", 0), (stopped.GetProperty("error").GetProperty("code").GetString(), stopped.GetProperty("committed").GetInt32()));
        Assert.All((await Ok(failingClient, "status", new { })).GetProperty("indexes").EnumerateArray(), index => Assert.False(index.GetProperty("ready").GetBoolean()));

        // Loading again loads every passage of the corpus and builds both indexes.
        var ollama = new FakeVectorOllama();
        using var app = App(ollama, corpusDirectory);
        using var client = app.CreateClient();
        var loaded = await Load(app, client);
        Assert.Equal((100, 100), (loaded.GetProperty("committed").GetInt32(), loaded.GetProperty("targetSize").GetInt32()));
        Assert.All((await Ok(client, "status", new { })).GetProperty("indexes").EnumerateArray(), index => Assert.True(index.GetProperty("ready").GetBoolean()));

        // Without the corpus files, the stored passages still count as a complete collection, and it can be searched.
        using var missingApp = App(new FakeVectorOllama(), Path.Combine(Path.GetTempPath(), "lab004-does-not-exist-" + Guid.NewGuid()));
        using var missingClient = missingApp.CreateClient();
        var status = await Ok(missingClient, "status", new { });
        Assert.False(status.GetProperty("corpus").GetProperty("available").GetBoolean());
        Assert.Equal(100, status.GetProperty("seedRecordsInTarget").GetInt32());
        var search = await Ok(missingClient, "search", new { text = "A searched text.", k = 5, methods = new[] { "exact" } });
        Assert.Equal(5, search.GetProperty("methods")[0].GetProperty("results").GetArrayLength());
    }
}
