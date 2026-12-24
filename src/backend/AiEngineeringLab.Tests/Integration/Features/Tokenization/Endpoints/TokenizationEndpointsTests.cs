using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AiEngineeringLab.Tests.Integration.Features.Tokenization.Endpoints;

public sealed class TokenizationEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string RunUrl = "/api/labs/tokenization/run";

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private static async Task<JsonElement> SingleError(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((int)response.StatusCode, body.RootElement.GetProperty("status").GetInt32());
        return Assert.Single(body.RootElement.GetProperty("errors").EnumerateArray()).Clone();
    }

    [Fact]
    public async Task Run_ReturnsOrderedTokensAndMetricsInCamelCase()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(RunUrl, new { text = "a program" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("Tiktoken (Microsoft.ML.Tokenizers 3.0.0)", root.GetProperty("tokenizer").GetString());
        Assert.Equal("o200k_base", root.GetProperty("encoding").GetString());
        Assert.Equal("utf16-code-unit", root.GetProperty("countingUnit").GetString());

        var tokens = root.GetProperty("tokens").EnumerateArray().ToArray();
        Assert.Equal(["a", " program"], tokens.Select(t => t.GetProperty("value").GetString()));
        Assert.Equal([0, 1], tokens.Select(t => t.GetProperty("index").GetInt32()));
        Assert.Equal(2193, tokens[1].GetProperty("id").GetInt32());

        var metrics = root.GetProperty("metrics");
        Assert.Equal(9, metrics.GetProperty("textLength").GetInt32());
        Assert.Equal(2, metrics.GetProperty("tokenCount").GetInt32());
    }

    [Fact]
    public async Task Run_PartialCharacterToken_HasNullValue()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(RunUrl, new { text = "👋🏽" });

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Contains(body.RootElement.GetProperty("tokens").EnumerateArray(),
            t => t.GetProperty("value").ValueKind == JsonValueKind.Null);
    }

    [Fact]
    public async Task Run_WhitespaceOnly_IsValid()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(RunUrl, Json("""{"text":"   "}"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("""{"text":""}""")]
    [InlineData("""{"text":null}""")]
    [InlineData("""{}""")]
    public async Task Run_MissingText_ReturnsTextRequired(string json)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(RunUrl, Json(json));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await SingleError(response);
        Assert.Equal("TEXT_REQUIRED", error.GetProperty("code").GetString());
        Assert.Equal("text", error.GetProperty("field").GetString());
    }

    [Fact]
    public async Task Run_TextTooLong_ReturnsParameters()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(RunUrl, new { text = new string('a', 5_001) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await SingleError(response);
        Assert.Equal("TEXT_TOO_LONG", error.GetProperty("code").GetString());
        Assert.Equal(5_000, error.GetProperty("parameters").GetProperty("max").GetInt32());
        Assert.Equal(5_001, error.GetProperty("parameters").GetProperty("actual").GetInt32());
    }

    [Theory]
    [InlineData("""not json""")]
    [InlineData("""{"text":42}""")]
    [InlineData("""null""")]
    [InlineData("")]
    public async Task Run_MalformedRequest_ReturnsInvalidRequest(string json)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(RunUrl, Json(json));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_REQUEST", (await SingleError(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Run_LoneSurrogateEscape_IsRejectedWithAStableCode()
    {
        using var client = factory.CreateClient();

        // JSON can carry a lone surrogate as an escape. System.Text.Json rejects it while reading the body,
        // so the answer is INVALID_REQUEST; INVALID_UNICODE is covered by the validator's unit tests.
        using var response = await client.PostAsync(RunUrl, Json("""{"text":"a\ud800b"}"""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("INVALID_REQUEST", (await SingleError(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Run_StreamedBodyAboveOneMebibyte_WithoutContentLength_Returns413OnKestrel()
    {
        // The in-memory TestServer has no IHttpMaxRequestBodySizeFeature, so this test runs the API on real
        // Kestrel (WebApplicationFactory.UseKestrel, ASP.NET Core 10) on a free loopback port.
        using var kestrel = new WebApplicationFactory<Program>();
        kestrel.UseKestrel(0);
        kestrel.StartServer();
        using var client = kestrel.CreateClient();

        // No Content-Length header, so the early header check does not apply: the 1 MiB limit must be
        // enforced while the body is read.
        var json = Encoding.UTF8.GetBytes($$"""{"text":"{{new string('a', 1_100_000)}}"}""");
        using var content = new StreamContent(new NonSeekableStream(json));
        content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, RunUrl) { Content = content };
        request.Headers.TransferEncodingChunked = true;
        Assert.Null(content.Headers.ContentLength);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("INVALID_REQUEST", (await SingleError(response)).GetProperty("code").GetString());
    }

    /// <summary>A stream whose length is unknown, so HttpClient cannot send a Content-Length header.</summary>
    private sealed class NonSeekableStream(byte[] data) : MemoryStream(data)
    {
        public override bool CanSeek => false;
    }

    [Fact]
    public async Task Run_BodyAboveOneMebibyte_Returns413()
    {
        using var client = factory.CreateClient();

        var json = $$"""{"text":"{{new string('a', 1_100_000)}}"}""";
        using var response = await client.PostAsync(RunUrl, Json(json));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("INVALID_REQUEST", (await SingleError(response)).GetProperty("code").GetString());
    }
}
