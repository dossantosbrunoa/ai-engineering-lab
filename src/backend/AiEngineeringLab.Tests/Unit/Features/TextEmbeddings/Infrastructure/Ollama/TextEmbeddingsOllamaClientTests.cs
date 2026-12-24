using AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure;
using AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure.Ollama;
using AiEngineeringLab.Tests.TestSupport.Features.TextEmbeddings;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Unit.Features.TextEmbeddings.Infrastructure.Ollama;

public sealed class TextEmbeddingsOllamaClientTests
{
    [Theory]
    [InlineData("http://127.0.0.1:11434", "http://127.0.0.1:11434/", "http://127.0.0.1:11434/api/embed")]
    [InlineData("http://127.0.0.1:11434/", "http://127.0.0.1:11434/", "http://127.0.0.1:11434/api/embed")]
    [InlineData("http://proxy.test/ollama", "http://proxy.test/ollama/", "http://proxy.test/ollama/api/embed")]
    // An escaped slash stays escaped, and the slash goes at the end of the path, not after the query.
    [InlineData("http://proxy.test/a%2Fb", "http://proxy.test/a%2Fb/", "http://proxy.test/a%2Fb/api/embed")]
    [InlineData("http://proxy.test/x?k=v", "http://proxy.test/x/?k=v", "http://proxy.test/x/api/embed")]
    public void OllamaBaseUrl_AlwaysEndsWithASlash_SoItsPathIsKept(string configured, string expected, string embedUrl)
    {
        var baseAddress = TextEmbeddingsOllamaClient.WithTrailingSlash(new Uri(configured));

        Assert.Equal(expected, baseAddress.AbsoluteUri);
        Assert.Equal(embedUrl, new Uri(baseAddress, "api/embed").AbsoluteUri);
    }

    [Fact]
    public async Task Client_CancelledByTheLearner_IsNotATimeout()
    {
        var handler = new FakeOllamaHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("unreachable");
        });
        var client = new TextEmbeddingsOllamaClient(
            new HttpClient(handler) { BaseAddress = new Uri("http://ollama.test/") },
            Options.Create(new TextEmbeddingsOptions { Timeout = TimeSpan.FromMinutes(1) }),
            NullLogger<TextEmbeddingsOllamaClient>.Instance);
        using var learner = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.EmbedAsync("A", "B", learner.Token));
    }
}
