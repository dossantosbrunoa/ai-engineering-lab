using AiEngineeringLab.Infrastructure.Configuration;
using AiEngineeringLab.Infrastructure.Ollama;
using AiEngineeringLab.Tests.TestSupport.Features.TextEmbeddings;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Unit.Infrastructure.Ollama;

public sealed class TextEmbeddingsOllamaClientTests
{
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
