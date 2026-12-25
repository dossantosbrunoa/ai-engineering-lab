using AiEngineeringLab.Api.Features.TextEmbeddings;
using AiEngineeringLab.Application.UseCases.TextEmbeddings;
using AiEngineeringLab.Domain.Embeddings;
using AiEngineeringLab.Infrastructure.Configuration;
using AiEngineeringLab.Infrastructure.Ollama;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Integration.Api.Features.TextEmbeddings;

/// <summary>
/// The lab with a real Ollama: the use case, the client and the model. Checks the integration, never the meaning of the
/// scores. Skipped unless AI_LAB_OLLAMA_URL is set.
/// </summary>
[Trait("Category", "Ollama")]
public sealed class TextEmbeddingsOllamaTests
{
    private static readonly TextEmbeddingsOptions Settings = new()
    {
        OllamaBaseUrl = new Uri(Environment.GetEnvironmentVariable(OllamaFactAttribute.Variable) ?? "http://127.0.0.1:11434"),
        // The first request also loads the model, which can be slow on a CPU.
        Timeout = TimeSpan.FromMinutes(2),
    };

    private static TextEmbeddingsUseCase CreateUseCase()
    {
        var options = Options.Create(Settings);
        var client = new TextEmbeddingsOllamaClient(
            // The same base address rule as the app (InfrastructureServices).
            new HttpClient { BaseAddress = OllamaHttp.WithTrailingSlash(Settings.OllamaBaseUrl), Timeout = Timeout.InfiniteTimeSpan },
            options,
            NullLogger<TextEmbeddingsOllamaClient>.Instance);
        return new TextEmbeddingsUseCase(client, Options.Create(new TextEmbeddingsSettings()));
    }

    private static async Task<TextEmbeddingsResult> Run(string textA, string textB)
    {
        var outcome = await CreateUseCase().RunAsync(new TextEmbeddingsInput(textA, textB), CancellationToken.None);
        Assert.Null(outcome.Error);
        return outcome.Value!;
    }

    [OllamaFact]
    public async Task RealModel_ReturnsTwoFiniteVectorsOfTheExpectedSize()
    {
        var response = await Run("O cachorro está dormindo", "The dog is sleeping");

        Assert.Equal("embeddinggemma:300m-qat-q4_0", response.Model);
        Assert.Equal(768, response.EmbeddingA.Length);
        Assert.All([response.EmbeddingA, response.EmbeddingB], vector => Assert.All(vector, value => Assert.True(float.IsFinite(value))));
        Assert.InRange(response.CosineSimilarity, -1, 1);
    }

    [OllamaFact]
    public async Task RealModel_IdenticalTexts_AreAlmostExactly1()
    {
        var response = await Run("Cachorro", "Cachorro");

        Assert.Equal(1, response.CosineSimilarity, 1e-5);
    }

    [OllamaFact]
    public async Task RealModel_AcceptsTheLongestAllowedTextOfRareCharacters()
    {
        // The worst case for the 600 code unit limit: rare CJK characters, which the model may split into
        // several pieces each. With truncate = false, Ollama would return an error if it did not fit.
        var rare = string.Concat(Enumerable.Range(0, TextEmbeddingsValidator.MaxTextLength).Select(i => (char)(0x9F00 + i % 160)));

        var response = await Run(rare, rare);

        Assert.Equal(768, response.EmbeddingA.Length);
    }
}
