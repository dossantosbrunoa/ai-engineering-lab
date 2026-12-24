using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AiEngineeringLab.Tests.Integration.Features.Vectorization.Endpoints;

public sealed class VectorizationEndpointsTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string RunUrl = "/api/labs/vectorization/run";

    private static readonly string[] ResponseProperties =
    [
        "strategy", "ngramSize", "vocabulary", "vectors", "termCounts",
        "documentFrequencies", "inverseDocumentFrequencies", "metrics",
    ];

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    private async Task<(HttpStatusCode Status, JsonElement Body)> Post(string json)
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsync(RunUrl, Json(json));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (response.StatusCode, body.RootElement.Clone());
    }

    private static string[] Codes(JsonElement problem) =>
        problem.GetProperty("errors").EnumerateArray().Select(error => error.GetProperty("code").GetString()!).ToArray();

    private static async Task<JsonElement> Problem(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((int)response.StatusCode, body.RootElement.GetProperty("status").GetInt32());
        return body.RootElement.Clone();
    }

    // ---- Successful responses ----

    [Fact]
    public async Task Run_Tfidf_ReturnsEveryValueThatExplainsTheWeights()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            RunUrl, new { documents = new[] { "b a b", "a" }, strategy = "tfidf", ngramSize = (int?)null });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;

        Assert.Equal(ResponseProperties, root.EnumerateObject().Select(property => property.Name));
        Assert.Equal("tfidf", root.GetProperty("strategy").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("ngramSize").ValueKind);
        Assert.Equal("""["a","b"]""", root.GetProperty("vocabulary").GetRawText());
        Assert.Equal("[[1,2],[1,0]]", root.GetProperty("termCounts").GetRawText());
        Assert.Equal("[2,1]", root.GetProperty("documentFrequencies").GetRawText());

        // Not rounded: 1 + ln(3/2), and twice that value for the two occurrences of "b".
        Assert.Equal(1.4054651081081644, root.GetProperty("inverseDocumentFrequencies")[1].GetDouble(), 1e-10);
        Assert.Equal(2.8109302162163288, root.GetProperty("vectors")[0][1].GetDouble(), 1e-10);

        var metrics = root.GetProperty("metrics");
        Assert.Equal(["documentCount", "vocabularySize", "termCount"], metrics.EnumerateObject().Select(property => property.Name));
        Assert.Equal(2, metrics.GetProperty("documentCount").GetInt32());
        Assert.Equal(2, metrics.GetProperty("vocabularySize").GetInt32());
        Assert.Equal(4, metrics.GetProperty("termCount").GetInt32());
    }

    [Theory]
    [InlineData("""{"documents":["b a b","a"],"strategy":"bagOfWords","ngramSize":null}""", "null", "[[1,2],[1,0]]")]
    [InlineData("""{"documents":["b a b","a"],"strategy":"bagOfWords"}""", "null", "[[1,2],[1,0]]")]
    [InlineData("""{"documents":["b a b","a"],"strategy":"bagOfWords","ngramSize":99}""", "null", "[[1,2],[1,0]]")]
    [InlineData("""{"documents":["b a b","a"],"strategy":"ngrams","ngramSize":2}""", "2", "[[1,1],[0,0]]")]
    public async Task Run_CountStrategies_SendExplicitNulls(string json, string ngramSize, string vectors)
    {
        var (status, root) = await Post(json);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(ResponseProperties, root.EnumerateObject().Select(property => property.Name));
        Assert.Equal(ngramSize, root.GetProperty("ngramSize").GetRawText());
        Assert.Equal(vectors, root.GetProperty("vectors").GetRawText()); // Counts are whole numbers in the JSON.
        Assert.Equal(JsonValueKind.Null, root.GetProperty("termCounts").ValueKind);
        Assert.Equal(JsonValueKind.Null, root.GetProperty("documentFrequencies").ValueKind);
        Assert.Equal(JsonValueKind.Null, root.GetProperty("inverseDocumentFrequencies").ValueKind);
    }

    [Fact]
    public async Task Run_EmptyVocabulary_Returns200WithEmptyArrays()
    {
        var (status, root) = await Post("""{"documents":["?!","…"],"strategy":"tfidf"}""");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("[]", root.GetProperty("vocabulary").GetRawText());
        Assert.Equal("[[],[]]", root.GetProperty("vectors").GetRawText());
        Assert.Equal("[[],[]]", root.GetProperty("termCounts").GetRawText());
        Assert.Equal("[]", root.GetProperty("documentFrequencies").GetRawText());
        Assert.Equal("[]", root.GetProperty("inverseDocumentFrequencies").GetRawText());
    }

    // ---- Errors ----

    [Fact]
    public async Task Run_SeveralErrors_ReturnsProblemDetailsWithAllOfThem()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(
            RunUrl, Json("""{"documents":["ok"," ",null],"strategy":"ngrams","ngramSize":1}"""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await Problem(response);
        Assert.Equal(["type", "title", "status", "errors"], problem.EnumerateObject().Select(property => property.Name));
        Assert.Equal(["DOCUMENT_REQUIRED", "DOCUMENT_REQUIRED", "NGRAM_SIZE_OUT_OF_RANGE"], Codes(problem));

        var errors = problem.GetProperty("errors");
        Assert.Equal("""{"code":"DOCUMENT_REQUIRED","field":"documents[1]","parameters":{"index":1}}""", errors[0].GetRawText());
        Assert.Equal("documents[2]", errors[1].GetProperty("field").GetString());
        Assert.Equal("""{"min":2,"max":3,"actual":1}""", errors[2].GetProperty("parameters").GetRawText());
    }

    [Theory]
    [InlineData("""{"strategy":"bagOfWords"}""")]
    [InlineData("""{"documents":null,"strategy":"bagOfWords"}""")]
    [InlineData("""{"documents":[],"strategy":"bagOfWords"}""")]
    public async Task Run_NoDocuments_ReturnsDocumentsRequiredWithExplicitNullParameters(string json)
    {
        var (status, problem) = await Post(json);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(
            """[{"code":"DOCUMENTS_REQUIRED","field":"documents","parameters":null}]""", problem.GetProperty("errors").GetRawText());
    }

    [Fact]
    public async Task Run_TwoHundredThousandInvalidDocuments_ReturnsOneSmallError()
    {
        var json = $$"""{"documents":[{{string.Join(',', Enumerable.Repeat("null", 200_000))}}],"strategy":"tfidf"}""";
        Assert.InRange(json.Length, 1_000_000, 1_048_576);

        var (status, problem) = await Post(json);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(["TOO_MANY_DOCUMENTS"], Codes(problem));
        Assert.InRange(problem.GetRawText().Length, 1, 1_000);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("""{"documents":"a","strategy":"bagOfWords"}""")]
    [InlineData("""{"documents":[1],"strategy":"bagOfWords"}""")]
    [InlineData("""{"documents":["a"],"strategy":1}""")]
    public async Task Run_UnreadableRequest_ReturnsOnlyInvalidRequest(string json)
    {
        var (status, problem) = await Post(json);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("""[{"code":"INVALID_REQUEST","field":null,"parameters":null}]""", problem.GetProperty("errors").GetRawText());
    }

    // The existing JSON settings read numbers from strings; the specification keeps that behavior.
    [Theory]
    [InlineData("2", null)]
    [InlineData("3", null)]
    [InlineData("\"2\"", null)]
    [InlineData("\"two\"", "INVALID_REQUEST")]
    [InlineData("2.0", "INVALID_REQUEST")]
    [InlineData("2.5", "INVALID_REQUEST")]
    [InlineData("2e0", "INVALID_REQUEST")]
    [InlineData("true", "INVALID_REQUEST")]
    [InlineData("99999999999", "INVALID_REQUEST")]
    [InlineData("null", "NGRAM_SIZE_REQUIRED")]
    [InlineData("1", "NGRAM_SIZE_OUT_OF_RANGE")]
    [InlineData("4", "NGRAM_SIZE_OUT_OF_RANGE")]
    public async Task Run_NgramSizeValues_AreHandledAsSpecified(string ngramSize, string? expectedCode)
    {
        var (status, root) = await Post($$"""{"documents":["a b c"],"strategy":"ngrams","ngramSize":{{ngramSize}}}""");

        if (expectedCode is null)
        {
            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(ngramSize.Trim('"'), root.GetProperty("ngramSize").GetRawText());
        }
        else
        {
            Assert.Equal(HttpStatusCode.BadRequest, status);
            Assert.Equal([expectedCode], Codes(root));
        }
    }

    [Fact]
    public async Task Run_UnreadableUnusedSize_IsStillAnInvalidRequest()
    {
        // The JSON is read before the strategy is checked.
        var (status, problem) = await Post("""{"documents":["a"],"strategy":"bagOfWords","ngramSize":"two"}""");

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(["INVALID_REQUEST"], Codes(problem));
    }

    [Fact]
    public async Task Run_LoneSurrogateEscape_ReturnsInvalidRequest()
    {
        // System.Text.Json rejects it while reading the body, so the validator's INVALID_UNICODE (covered by
        // its own tests) is not reached. The page checks for it before sending the request.
        var (status, problem) = await Post("""{"documents":["ok","a\ud800b"],"strategy":"bagOfWords"}""");

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(["INVALID_REQUEST"], Codes(problem));
    }

    [Theory]
    [InlineData("bagOfWords")]
    [InlineData("ngrams")]
    [InlineData("tfidf")]
    public async Task Run_UFffe_ReturnsInvalidUnicodeInsteadOfA500(string strategy)
    {
        // Runs on Windows locally and on Linux in CI: string.Normalize can behave differently on each.
        var (status, problem) = await Post(
            $$"""{"documents":["ok","a\uFFFEé"],"strategy":"{{strategy}}","ngramSize":2}""");

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(
            """[{"code":"INVALID_UNICODE","field":"documents[1]","parameters":{"index":1}}]""",
            problem.GetProperty("errors").GetRawText());
    }

    [Fact]
    public async Task Run_BodyAboveOneMebibyte_Returns413()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(
            RunUrl, Json($$"""{"documents":["{{new string('a', 1_100_000)}}"],"strategy":"bagOfWords"}"""));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal(["INVALID_REQUEST"], Codes(await Problem(response)));
    }

    [Fact]
    public async Task Run_StreamedBodyAboveOneMebibyte_WithoutContentLength_Returns413OnKestrel()
    {
        // The in-memory TestServer does not enforce the limit while reading, so this test uses real Kestrel
        // on a free loopback port.
        using var kestrel = new WebApplicationFactory<Program>();
        kestrel.UseKestrel(0);
        kestrel.StartServer();
        using var client = kestrel.CreateClient();

        var json = Encoding.UTF8.GetBytes($$"""{"documents":["{{new string('a', 1_100_000)}}"],"strategy":"bagOfWords"}""");
        using var content = new StreamContent(new NonSeekableStream(json));
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var request = new HttpRequestMessage(HttpMethod.Post, RunUrl) { Content = content };
        request.Headers.TransferEncodingChunked = true;
        Assert.Null(content.Headers.ContentLength);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal(["INVALID_REQUEST"], Codes(await Problem(response)));
    }

    /// <summary>A stream whose length is unknown, so HttpClient cannot send a Content-Length header.</summary>
    private sealed class NonSeekableStream(byte[] data) : MemoryStream(data)
    {
        public override bool CanSeek => false;
    }
}
