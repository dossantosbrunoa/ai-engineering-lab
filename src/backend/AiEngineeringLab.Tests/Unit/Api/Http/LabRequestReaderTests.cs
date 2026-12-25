using System.Text;
using AiEngineeringLab.Api.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Unit.Api.Http;

public sealed class LabRequestReaderTests
{
    private const long MaxBodyBytes = 50;

    private sealed record Sample(string? Text, int? Size);

    private sealed class BodySizeFeature : IHttpMaxRequestBodySizeFeature
    {
        public bool IsReadOnly => false;

        public long? MaxRequestBodySize { get; set; }
    }

    /// <summary>A body that the server stops reading, because it passed the limit.</summary>
    private sealed class TooLargeStream : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            throw new BadHttpRequestException("too large", StatusCodes.Status413PayloadTooLarge);
    }

    private static DefaultHttpContext Context(string body) =>
        new() { Request = { Body = new MemoryStream(Encoding.UTF8.GetBytes(body)) } };

    private static Task<(Sample? Request, IResult? Problem)> Read(HttpContext context) =>
        LabRequestReader.ReadAsync<Sample>(
            context.Request, Options.Create(new JsonOptions()), MaxBodyBytes, "Invalid sample request", CancellationToken.None);

    private static void AssertProblem((Sample? Request, IResult? Problem) result, int status, string title)
    {
        Assert.Null(result.Request);
        var problem = Assert.IsType<JsonHttpResult<LabProblem>>(result.Problem).Value!;
        Assert.Equal((status, title), (problem.Status, problem.Title));
        Assert.Equal("INVALID_REQUEST", Assert.Single(problem.Errors).Code);
    }

    [Fact]
    public async Task ReadableBody_ReturnsTheRequest_AndSetsTheServersLimit()
    {
        var context = Context("""{"text":"abc","size":3}""");
        var limit = new BodySizeFeature();
        context.Features.Set<IHttpMaxRequestBodySizeFeature>(limit);

        var (request, problem) = await Read(context);

        Assert.Equal(new Sample("abc", 3), request);
        Assert.Null(problem);
        Assert.Equal(MaxBodyBytes, limit.MaxRequestBodySize);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{\"text\":")]
    [InlineData("{\"size\":\"three\"}")]
    public async Task UnreadableBody_IsABadRequestWithTheLabsTitle(string body) =>
        AssertProblem(await Read(Context(body)), 400, "Invalid sample request");

    [Fact]
    public async Task DeclaredLengthAboveTheLimit_IsTooLarge_AndTheLimitItselfIsNot()
    {
        var above = Context("{}");
        above.Request.ContentLength = MaxBodyBytes + 1;
        AssertProblem(await Read(above), 413, "Request body too large");

        var atTheLimit = Context("{}");
        atTheLimit.Request.ContentLength = MaxBodyBytes;
        Assert.NotNull((await Read(atTheLimit)).Request);
    }

    [Fact]
    public async Task BodyWithoutLength_IsTooLargeWhenTheServerStopsReadingIt()
    {
        var context = new DefaultHttpContext { Request = { Body = new TooLargeStream() } };

        AssertProblem(await Read(context), 413, "Request body too large");
    }
}
