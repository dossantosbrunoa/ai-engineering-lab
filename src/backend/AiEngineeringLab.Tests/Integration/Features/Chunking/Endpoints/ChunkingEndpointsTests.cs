using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AiEngineeringLab.Tests.Integration.Features.Chunking.Endpoints;

public sealed class ChunkingEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string RunUrl = "/api/labs/chunking/run";

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    [Fact]
    public async Task Run_ReturnsChunksAndMetricsInCamelCase()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(RunUrl, new
        {
            text = "The cat sat on the mat.",
            strategy = "fixed",
            chunkSize = 10,
            overlap = 3,
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("fixed", root.GetProperty("strategy").GetString());
        Assert.Equal(10, root.GetProperty("configuration").GetProperty("chunkSize").GetInt32());
        Assert.Equal("utf16-code-unit", root.GetProperty("countingUnit").GetString());

        var secondChunk = root.GetProperty("chunks")[1];
        Assert.Equal(7, secondChunk.GetProperty("start").GetInt32());
        Assert.Equal(17, secondChunk.GetProperty("end").GetInt32());
        Assert.Equal(3, secondChunk.GetProperty("overlapWithPrevious").GetInt32());
        Assert.True(secondChunk.GetProperty("endsMidWord").GetBoolean());
        Assert.Equal(" sat on th", secondChunk.GetProperty("content").GetString());

        Assert.Equal(6, root.GetProperty("metrics").GetProperty("repeatedLength").GetInt32());
    }

    [Fact]
    public async Task Run_ParagraphStrategy_ReturnsNullConfiguration()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(RunUrl, Json("""{"text":"A\n\nB","strategy":"paragraph"}"""));

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var configuration = body.RootElement.GetProperty("configuration");
        Assert.Equal(JsonValueKind.Null, configuration.GetProperty("chunkSize").ValueKind);
        Assert.Equal(JsonValueKind.Null, configuration.GetProperty("overlap").ValueKind);
    }

    [Fact]
    public async Task Run_InvalidSettings_ReturnsProblemDetailsWithStableCodes()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(RunUrl, Json("""{"text":"abc","strategy":"fixed","chunkSize":80,"overlap":80}"""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal(400, root.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(root.GetProperty("title").GetString()));

        var error = Assert.Single(root.GetProperty("errors").EnumerateArray());
        Assert.Equal("OVERLAP_OUT_OF_RANGE", error.GetProperty("code").GetString());
        Assert.Equal("overlap", error.GetProperty("field").GetString());
        var parameters = error.GetProperty("parameters");
        Assert.Equal(0, parameters.GetProperty("min").GetInt32());
        Assert.Equal(79, parameters.GetProperty("max").GetInt32());
        Assert.Equal(80, parameters.GetProperty("actual").GetInt32());
    }

    [Theory]
    [InlineData("{not json")]
    [InlineData("""{"text":"abc","strategy":"fixed","chunkSize":"eighty"}""")]
    [InlineData("""{"text":"abc","strategy":"fixed","chunkSize":10.5}""")]
    [InlineData("null")]
    [InlineData("")]
    public async Task Run_MalformedBody_ReturnsInvalidRequest(string json)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(RunUrl, Json(json));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var error = Assert.Single(body.RootElement.GetProperty("errors").EnumerateArray());
        Assert.Equal("INVALID_REQUEST", error.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Run_BodyOverOneMegabyte_IsRejected()
    {
        using var client = factory.CreateClient();
        var json = $$"""{"text":"{{new string('a', 1_048_576)}}","strategy":"fixed","chunkSize":80}""";

        using var response = await client.PostAsync(RunUrl, Json(json));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("INVALID_REQUEST", body.RootElement.GetProperty("errors")[0].GetProperty("code").GetString());
    }

    [Fact]
    public async Task SampleEndpoint_DoesNotExist()
    {
        // ADR-005: the sample is a static frontend resource; the API only processes text.
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/labs/chunking/sample");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
