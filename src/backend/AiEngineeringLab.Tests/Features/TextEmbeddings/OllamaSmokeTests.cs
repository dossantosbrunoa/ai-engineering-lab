using AiEngineeringLab.Api.Features.TextEmbeddings.Application;
using AiEngineeringLab.Api.Features.TextEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TextEmbeddings.Endpoints;
using AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure;
using AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure.Ollama;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Features.TextEmbeddings;

/// <summary>
/// Skipped unless AI_LAB_OLLAMA_URL is set (for example http://127.0.0.1:11434), because it needs a running
/// Ollama with the model already downloaded. It checks the integration, never the meaning of the scores.
/// </summary>
public sealed class OllamaFactAttribute : FactAttribute
{
    public const string Variable = "AI_LAB_OLLAMA_URL";

    public OllamaFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"Set {Variable} to run this test against a real Ollama.";
        }
    }
}

[Trait("Category", "Ollama")]
public sealed class OllamaSmokeTests
{
    private static readonly TextEmbeddingsOptions Settings = new()
    {
        OllamaBaseUrl = new Uri(Environment.GetEnvironmentVariable(OllamaFactAttribute.Variable) ?? "http://127.0.0.1:11434"),
        // The first request also loads the model, which can be slow on a CPU.
        Timeout = TimeSpan.FromMinutes(2),
    };

    private static TextEmbeddingsRunner CreateRunner()
    {
        var options = Options.Create(Settings);
        var client = new TextEmbeddingsOllamaClient(
            // The same base address rule as the app (AddTextEmbeddings).
            new HttpClient { BaseAddress = TextEmbeddingsOllamaClient.WithTrailingSlash(Settings.OllamaBaseUrl), Timeout = Timeout.InfiniteTimeSpan },
            options,
            NullLogger<TextEmbeddingsOllamaClient>.Instance);
        return new TextEmbeddingsRunner(client, options, NullLogger<TextEmbeddingsRunner>.Instance);
    }

    private static async Task<TextEmbeddingsResponse> Run(string textA, string textB)
    {
        var outcome = await CreateRunner().RunAsync(new TextEmbeddingsRequest(textA, textB), CancellationToken.None);
        Assert.Null(outcome.ErrorCode);
        return outcome.Response!;
    }

    [OllamaFact]
    public async Task RealModel_ReturnsTwoFiniteVectorsOfTheExpectedSize()
    {
        var response = await Run("O cachorro está dormindo", "The dog is sleeping");

        Assert.Equal("embeddinggemma:300m-qat-q4_0", response.Model);
        Assert.Equal(768, response.Dimensions);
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
        var rare = string.Concat(Enumerable.Range(0, TextEmbeddingsLimits.MaxTextLength).Select(i => (char)(0x9F00 + i % 160)));

        var response = await Run(rare, rare);

        Assert.Equal(768, response.Dimensions);
    }
}
