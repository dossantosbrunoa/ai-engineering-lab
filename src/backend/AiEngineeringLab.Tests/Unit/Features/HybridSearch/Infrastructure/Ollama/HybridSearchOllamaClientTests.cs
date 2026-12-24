using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Ollama;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Infrastructure.Ollama;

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
