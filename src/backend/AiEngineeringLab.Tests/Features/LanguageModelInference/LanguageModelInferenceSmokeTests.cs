using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiEngineeringLab.Api.Features.LanguageModelInference.Application;
using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure;
using AiEngineeringLab.Tests.Features.TextEmbeddings;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace AiEngineeringLab.Tests.Features.LanguageModelInference;

/// <summary>
/// Skipped unless AI_LAB_OLLAMA_URL is set (for example http://127.0.0.1:11434), because it needs a running Ollama with
/// qwen3:4b downloaded. It checks the integration and the structure of the trace, never the wording or the numbers,
/// which can change between runs. The first run can take minutes while the model loads.
/// </summary>
[Trait("Category", "Ollama")]
public sealed class LanguageModelInferenceSmokeTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private HttpClient CreateClient() =>
        factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.PostConfigure<LanguageModelInferenceOptions>(options =>
                options.OllamaBaseUrl = new Uri(Environment.GetEnvironmentVariable(OllamaFactAttribute.Variable)!))))
        .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static async Task<JsonElement> Run(HttpClient client, object request)
    {
        client.Timeout = TimeSpan.FromMinutes(6);
        using var response = await client.PostAsJsonAsync("/api/labs/language-model-inference/run", request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{(int)response.StatusCode}: {text}");
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    private static void AssertValidTrace(JsonElement body, int maxNewTokens)
    {
        var steps = body.GetProperty("steps").EnumerateArray().ToList();
        Assert.InRange(steps.Count, 0, maxNewTokens);
        Assert.Contains(body.GetProperty("stopReason").GetString(), new[] { "length", "stop" });
        foreach (var step in steps)
        {
            Assert.InRange(step.GetProperty("probability").GetDouble(), 0, 1 + InferenceTraceMapper.Tolerance);
            Assert.InRange(step.GetProperty("candidates").GetArrayLength(), 1, 5);
        }

        // The pieces put together are the generated text (true for plain text; multi-byte merges are flagged).
        Assert.Equal(body.GetProperty("generatedText").GetString(), string.Concat(steps.Select(s => s.GetProperty("text").GetString())));
    }

    [OllamaFact]
    public async Task Greedy_OneToken_TakesTheTopCandidate()
    {
        using var client = CreateClient();
        var body = await Run(client, new { text = "The sky is", selection = "greedy", maxNewTokens = 1 });

        AssertValidTrace(body, 1);
        var step = Assert.Single(body.GetProperty("steps").EnumerateArray());
        if (step.GetProperty("warnings").GetArrayLength() == 0) Assert.Equal(0, step.GetProperty("selectedRank").GetInt32());
    }

    [OllamaFact]
    public async Task Sampling_InPortuguese_ReturnsABoundedTrace()
    {
        using var client = CreateClient();
        var body = await Run(client, new { text = "O céu é", selection = "sampling", temperature = 1.0, seed = 1, maxNewTokens = 4 });

        AssertValidTrace(body, 4);
        Assert.Equal(1.0, body.GetProperty("settings").GetProperty("temperature").GetDouble());
    }
}
