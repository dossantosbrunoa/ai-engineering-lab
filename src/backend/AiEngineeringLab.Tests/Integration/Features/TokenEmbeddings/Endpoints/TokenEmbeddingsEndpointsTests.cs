using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Application.Interfaces;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Endpoints;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static AiEngineeringLab.Tests.TestSupport.Features.TokenEmbeddings.TokenEmbeddingsFixtures;

namespace AiEngineeringLab.Tests.Integration.Features.TokenEmbeddings.Endpoints;

/// <summary>
/// The LAB-007 endpoints with the committed tokenizer and the tiny checkpoint (no download, no Python). The texts use
/// digits and spaces, whose IDs fit the tiny table.
/// </summary>
public sealed class TokenEmbeddingsEndpointsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Prefix = "/api/labs/token-embeddings/";

    private const string AbortHeader = "X-Test-Client-Aborted";

    private WebApplicationFactory<Program> App(string? modelDirectory = null, Action<TokenEmbeddingsOptions>? configure = null) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(TinySpec);
            services.AddSingleton<IStartupFilter, ClientAbortFilter>();
            services.PostConfigure<TokenEmbeddingsOptions>(options =>
            {
                options.ModelDirectory = modelDirectory ?? CreateTinyModelFolder();
                configure?.Invoke(options);
            });
        }));

    /// <summary>The real class behind the interface, to check whether the layers are loaded.</summary>
    private static ModelHolder Holder(WebApplicationFactory<Program> app) =>
        Assert.IsType<ModelHolder>(app.Services.GetRequiredService<IModelHolder>());

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Post(HttpClient client, string path, object body)
    {
        using var response = await client.PostAsJsonAsync(Prefix + path, body);
        var content = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(content.Length == 0 ? "{}" : content);
        return (response.StatusCode, document.RootElement.Clone());
    }

    private static string[] Codes(JsonElement problem) =>
        [.. problem.GetProperty("errors").EnumerateArray().Select(error => error.GetProperty("code").GetString()!)];

    private static object Selection(string a, string b, int positionA, int positionB) =>
        new { textA = a, textB = b, positionA, positionB };

    [Fact]
    public async Task Tokenize_ReturnsTheTokensOfBothSentences_AndTheModelIdentity()
    {
        using var client = App().CreateClient();

        var (status, body) = await Post(client, "tokenize", new { textA = "1 2 1 2", textB = "3 2" });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(32, body.GetProperty("maxTokens").GetInt32());
        Assert.Equal("tiny-qwen3", body.GetProperty("model").GetProperty("name").GetString());
        Assert.Equal(2, body.GetProperty("model").GetProperty("layersRun").GetInt32());
        var tokensA = body.GetProperty("a").GetProperty("tokens");
        Assert.Equal(7, tokensA.GetArrayLength());
        Assert.Equal(["1", " ", "2", " ", "1", " ", "2"], tokensA.EnumerateArray().Select(token => token.GetProperty("value").GetString()));
        Assert.Equal(tokensA[0].GetProperty("id").GetInt32(), tokensA[4].GetProperty("id").GetInt32());
        Assert.Equal("3 2", body.GetProperty("b").GetProperty("text").GetString());
    }

    [Fact]
    public async Task Requests_ReportTextErrors_BeforeAnyModelFileIsNeeded()
    {
        using var client = App(modelDirectory: Directory.CreateTempSubdirectory("lab007-empty-").FullName).CreateClient();

        var (status, body) = await Post(client, "tokenize", new { textA = "", textB = new string('1', 401) });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(["TEXT_REQUIRED", "TEXT_TOO_LONG"], Codes(body));
    }

    [Fact]
    public async Task EveryEndpoint_ReportsMissingModelFiles_AndTheApiStillStarts()
    {
        using var app = App(modelDirectory: Directory.CreateTempSubdirectory("lab007-empty-").FullName);
        using var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/health")).StatusCode);
        foreach (var (path, body) in new (string, object)[]
        {
            ("tokenize", new { textA = "1", textB = "2" }),
            ("compare-rows", Selection("1", "2", 0, 0)),
            ("run-layers", Selection("1 2", "3 2", 2, 2)),
        })
        {
            var (status, problem) = await Post(client, path, body);
            Assert.Equal(HttpStatusCode.Conflict, status);
            Assert.Equal(["MODEL_FILES_MISSING"], Codes(problem));
            Assert.Contains("model.safetensors", problem.GetProperty("errors")[0].GetProperty("parameters").GetProperty("files").EnumerateArray().Select(file => file.GetString()));
        }
    }

    [Fact]
    public async Task InvalidModelFiles_AreReportedWithAReason()
    {
        var folder = CreateTinyModelFolder();
        await File.AppendAllTextAsync(Path.Combine(folder, "model.safetensors"), "x");
        using var client = App(folder).CreateClient();

        var (status, problem) = await Post(client, "tokenize", new { textA = "1", textB = "2" });

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal(["MODEL_FILES_INVALID"], Codes(problem));
        Assert.Equal("size", problem.GetProperty("errors")[0].GetProperty("parameters").GetProperty("reason").GetString());
    }

    [Fact]
    public async Task TooManyTokens_IsReportedWithTheCount_AndNothingIsTruncated()
    {
        using var client = App().CreateClient();
        var text = string.Join(' ', Enumerable.Repeat('1', 17)); // 17 digits and 16 spaces: 33 tokens

        var (status, problem) = await Post(client, "tokenize", new { textA = text, textB = "1" });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        var error = problem.GetProperty("errors")[0];
        Assert.Equal("TOO_MANY_TOKENS", error.GetProperty("code").GetString());
        Assert.Equal("textA", error.GetProperty("field").GetString());
        Assert.Equal(33, error.GetProperty("parameters").GetProperty("actual").GetInt32());
    }

    [Fact]
    public async Task CompareRows_AcceptsAnyIdsAndPositionZero_WithoutLoadingTheLayers()
    {
        using var app = App();
        using var client = app.CreateClient();

        var (status, body) = await Post(client, "compare-rows", Selection("1 2", "1", 0, 0));
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.True(body.GetProperty("exactlyIdentical").GetBoolean());
        Assert.Equal(1.0, body.GetProperty("cosine").GetDouble(), 12);
        Assert.Equal(0.0, body.GetProperty("maxAbsDifference").GetDouble());
        // The preview is the start of the row and the tail its end, number for number (bit for bit as float32).
        using (var reader = SafetensorsReader.Open(Path.Combine(TinyFolder, "model.safetensors")))
        {
            var id = body.GetProperty("tokenA").GetProperty("id").GetInt32();
            var row = Qwen3ModelLoader.ReadEmbeddingRow(reader, TinySpec, id);
            Assert.Equal(row[..8].Select(BitConverter.SingleToInt32Bits), Floats(body.GetProperty("previewA")).Select(BitConverter.SingleToInt32Bits));
            Assert.Equal(row[^3..].Select(BitConverter.SingleToInt32Bits), Floats(body.GetProperty("tailA")).Select(BitConverter.SingleToInt32Bits));
        }
        Assert.Equal(8, body.GetProperty("previewB").GetArrayLength());
        Assert.Equal(Floats(body.GetProperty("tailA")), Floats(body.GetProperty("tailB")));

        var (_, different) = await Post(client, "compare-rows", Selection("1 2", "1", 2, 0));
        Assert.False(different.GetProperty("exactlyIdentical").GetBoolean());
        Assert.True(different.GetProperty("cosine").GetDouble() < 1.0);
        Assert.False(Holder(app).IsLoaded);
    }

    [Fact]
    public async Task Positions_AreChecked()
    {
        using var client = App().CreateClient();

        var (_, outOfRange) = await Post(client, "compare-rows", new { textA = "1 2", textB = "1", positionA = 3, positionB = (int?)null });
        Assert.Equal(["POSITION_OUT_OF_RANGE", "POSITION_OUT_OF_RANGE"], Codes(outOfRange));
        Assert.Equal(2, outOfRange.GetProperty("errors")[0].GetProperty("parameters").GetProperty("max").GetInt32());

        var (status, zero) = await Post(client, "run-layers", Selection("1 2", "1 2", 0, 2));
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(["POSITION_ZERO_NOT_ALLOWED"], Codes(zero));
        Assert.Equal("positionA", zero.GetProperty("errors")[0].GetProperty("field").GetString());

        var (_, differ) = await Post(client, "run-layers", Selection("1 2", "1 3", 2, 2));
        Assert.Equal(["TOKEN_IDS_DIFFER"], Codes(differ));
    }

    [Fact]
    public async Task RunLayers_ComparesEveryState_WithTheReference()
    {
        using var app = App();
        using var client = app.CreateClient();

        // Same prefix "1 2", different later text: the selected "2" stays exactly identical in every state.
        var (status, suffix) = await Post(client, "run-layers", Selection("1 2 3", "1 2 4 4", 2, 2));
        Assert.Equal(HttpStatusCode.OK, status);
        var states = suffix.GetProperty("states");
        Assert.Equal(3, states.GetArrayLength());
        Assert.All(states.EnumerateArray(), state => Assert.True(state.GetProperty("exactlyIdentical").GetBoolean()));
        Assert.Equal(1, suffix.GetProperty("reference").GetProperty("position").GetInt32()); // the space before "2"
        Assert.True(Holder(app).IsLoaded);

        // Different earlier text: the table row is identical, the layers are not.
        var (_, prefix) = await Post(client, "run-layers", Selection("1 2", "3 2", 2, 2));
        var changed = prefix.GetProperty("states");
        Assert.True(changed[0].GetProperty("exactlyIdentical").GetBoolean());
        Assert.False(changed[1].GetProperty("exactlyIdentical").GetBoolean());
        Assert.True(changed[1].GetProperty("maxAbsDifference").GetDouble() > 0);
        Assert.All(changed.EnumerateArray(), state => Assert.Equal(JsonValueKind.Number, state.GetProperty("referenceCosine").ValueKind));
    }

    [Fact]
    public async Task RunLayers_HasNoReference_WhenTheFirstSentenceHasNoOtherToken()
    {
        using var client = App().CreateClient();

        // "1 ": positions 0 ("1") and 1 (" "). Select the space; the only other token is at position 0.
        var (status, body) = await Post(client, "run-layers", Selection("1 ", "2 ", 1, 1));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("reference").ValueKind);
        Assert.All(body.GetProperty("states").EnumerateArray(), state => Assert.Equal(JsonValueKind.Null, state.GetProperty("referenceCosine").ValueKind));
    }

    [Fact]
    public async Task RunLayers_IsBusyWhileAnotherCalculationHoldsTheGate()
    {
        using var app = App();
        using var client = app.CreateClient();
        using var lease = app.Services.GetRequiredService<OperationGate>().TryEnter();
        Assert.NotNull(lease);

        var (status, problem) = await Post(client, "run-layers", Selection("1 2", "3 2", 2, 2));
        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal(["OPERATION_BUSY"], Codes(problem));

        // Tokenize and Compare table rows take no gate.
        Assert.Equal(HttpStatusCode.OK, (await Post(client, "compare-rows", Selection("1 2", "3 2", 2, 2))).Status);
    }

    [Fact]
    public async Task ConcurrentFirstRequests_OneRuns_TheOtherIsBusy_OrBothRunInTurn()
    {
        using var app = App();
        using var client = app.CreateClient();

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Post(client, "run-layers", Selection("1 2 1", "3 2 1", 2, 2))));

        Assert.Contains(results, result => result.Status == HttpStatusCode.OK);
        Assert.All(results, result => Assert.True(
            result.Status == HttpStatusCode.OK || (result.Status == HttpStatusCode.Conflict && Codes(result.Body).SequenceEqual(["OPERATION_BUSY"]))));
        // Whatever the order, the gate is free again afterwards.
        using var lease = app.Services.GetRequiredService<OperationGate>().TryEnter();
        Assert.NotNull(lease);
    }

    [Fact]
    public async Task Timeout_ReturnsTheLabsOwnCode_AndReleasesTheGate()
    {
        using var app = App(configure: options => options.Timeout = TimeSpan.FromTicks(1));
        using var client = app.CreateClient();

        var (status, problem) = await Post(client, "run-layers", Selection("1 2", "3 2", 2, 2));

        Assert.Equal(HttpStatusCode.GatewayTimeout, status);
        Assert.Equal(["COMPUTATION_TIMEOUT"], Codes(problem));
        Assert.False(Holder(app).IsLoaded); // the cancelled load left nothing behind
        using var lease = app.Services.GetRequiredService<OperationGate>().TryEnter();
        Assert.NotNull(lease);
    }

    [Fact]
    public async Task AFailedLoad_LeavesNothingBehind_AndALaterRequestSucceeds()
    {
        var folder = CreateTinyModelFolder();
        var weights = Path.Combine(folder, "model.safetensors");
        var original = await File.ReadAllBytesAsync(weights);
        File.Delete(weights);
        using var app = App(folder);
        using var client = app.CreateClient();

        Assert.Equal(["MODEL_FILES_MISSING"], Codes((await Post(client, "run-layers", Selection("1 2", "3 2", 2, 2))).Body));

        await File.WriteAllBytesAsync(weights, original); // the learner downloads the files and tries again
        Assert.Equal(HttpStatusCode.OK, (await Post(client, "run-layers", Selection("1 2", "3 2", 2, 2))).Status);
    }

    /// <summary>
    /// The client disconnects after its whole request has arrived (see <see cref="ClientAbortFilter"/>), so the body is
    /// read and the calculation starts with the request's token (RequestAborted) already cancelled. First while the
    /// layers load, then, with the model loaded, inside the layer calculation itself. The handler's own branch for a
    /// disconnected client answers with no body and status 200 (Results.Empty); an exception escaping the handler would
    /// give another status. It returns only after the calculation has stopped, so the gate is free afterwards, a
    /// cancelled load leaves nothing behind, and a later request works.
    /// </summary>
    [Fact]
    public async Task ClientDisconnect_DuringTheCalculation_StopsIt_ReleasesTheGate_AndALaterRequestSucceeds()
    {
        using var app = App();
        using var client = app.CreateClient();
        var holder = Holder(app);

        // 1. Disconnected during the first load.
        await AssertStoppedByDisconnect(app, client);
        Assert.False(holder.IsLoaded);

        // 2. Disconnected during the layer calculation of a loaded model.
        Assert.Equal(HttpStatusCode.OK, (await Post(client, "run-layers", Selection("1 2", "3 2", 2, 2))).Status);
        Assert.True(holder.IsLoaded);
        await AssertStoppedByDisconnect(app, client);

        Assert.Equal(HttpStatusCode.OK, (await Post(client, "run-layers", Selection("1 2", "3 2", 2, 2))).Status);
    }

    private static async Task AssertStoppedByDisconnect(WebApplicationFactory<Program> app, HttpClient client)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Prefix + "run-layers")
        {
            Content = JsonContent.Create(Selection("1 2", "3 2", 2, 2)),
        };
        request.Headers.Add(AbortHeader, "true");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode); // Results.Empty from the handler's disconnect branch
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync()); // no result and no problem body
        using var lease = app.Services.GetRequiredService<OperationGate>().TryEnter();
        Assert.NotNull(lease);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(-1, 2)]
    [InlineData(50, 0)]
    public void InvalidOptions_StopTheApiFromStarting(int timeoutSeconds, int parallelism)
    {
        using var app = App(configure: options =>
        {
            options.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
            options.MaxDegreeOfParallelism = parallelism;
        });

        var exception = Assert.ThrowsAny<Exception>(() => app.CreateClient());
        Assert.IsType<OptionsValidationException>(exception.GetBaseException(), exactMatch: false);
    }

    /// <summary>A request cancelled by the client before it is sent never reaches the handler; a later one works.</summary>
    [Fact]
    public async Task ClientCancellation_StopsTheRequest_AndReleasesTheGate()
    {
        using var app = App();
        using var client = app.CreateClient();
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.PostAsJsonAsync(Prefix + "run-layers", Selection("1 2", "3 2", 2, 2), cancelled.Token));

        Assert.Equal(HttpStatusCode.OK, (await Post(client, "run-layers", Selection("1 2", "3 2", 2, 2))).Status);
    }

    private static float[] Floats(JsonElement array) => [.. array.EnumerateArray().Select(item => item.GetSingle())];

    /// <summary>
    /// Simulates a client that disconnects once its whole request has arrived. For requests with
    /// <see cref="AbortHeader"/>, the body is read first and replaced by an in-memory copy that ignores cancellation (it
    /// has already arrived), and RequestAborted, the token the endpoint links with its timeout, is cancelled. Reading
    /// the body therefore succeeds, and the cancellation is first seen by the calculation.
    /// </summary>
    private sealed class ClientAbortFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, nextMiddleware) =>
            {
                if (context.Request.Headers.ContainsKey(AbortHeader))
                {
                    var arrived = new ArrivedBody();
                    await context.Request.Body.CopyToAsync(arrived);
                    arrived.Position = 0;
                    context.Request.Body = arrived;
                    context.RequestAborted = new CancellationToken(canceled: true);
                }
                await nextMiddleware(context);
            });
            next(app);
        };
    }

    /// <summary>A body that has fully arrived: reading it cannot be cancelled any more.</summary>
    private sealed class ArrivedBody : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            base.ReadAsync(buffer, CancellationToken.None);

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            base.ReadAsync(buffer, offset, count, CancellationToken.None);
    }

    [Fact]
    public async Task MalformedBody_IsAnInvalidRequest()
    {
        using var client = App().CreateClient();
        using var content = new StringContent("{", System.Text.Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(Prefix + "run-layers", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(["INVALID_REQUEST"], Codes(document.RootElement));
    }
}
