using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Application.UseCases.HybridSearch;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace AiEngineeringLab.Tests.Integration.Api.Features.HybridSearch;

/// <summary>
/// The whole JSON of LAB-005's successful responses, with every external resource replaced by a double. It runs in CI,
/// unlike the PostgreSQL tests.
/// </summary>
public sealed class HybridSearchContractTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HybridSearchFakes lab = new HybridSearchFakes().Loaded();

    private async Task<JsonNode> Post(string path, object body)
    {
        lab.Passages.Nearest = ["c", "a", "b", "d", "e"];
        using var client = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IHybridSearchDatabase>(lab.Database);
            services.AddSingleton<ICollectionRepository>(lab.Collection);
            services.AddSingleton<IPassagesRepository>(lab.Passages);
            services.AddSingleton<ICorpusReader>(lab.CorpusReader);
            services.AddSingleton<IExampleSearchesReader>(lab.ExampleSearches);
            services.AddSingleton<IHybridSearchOllamaClient>(lab.Ollama);
        })).CreateClient();
        using var response = await client.PostAsJsonAsync("/api/labs/hybrid-search/" + path, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
    }

    [Fact]
    public async Task Status_OfALoadedCollection()
    {
        JsonSnapshot.AssertMatches("HybridSearch", "status-response.json", await Post("status", new { }));
    }

    [Fact]
    public async Task Search_OfAJudgedExample()
    {
        var response = await Post("search", new { text = "red planet", k = 5 });

        // The only values that change between runs; HybridSearchUseCaseTests checks what they measure.
        var timings = response["timings"]!.AsObject();
        foreach (var name in timings.Select(time => time.Key).ToList()) timings[name] = 0.0;
        JsonSnapshot.AssertMatches("HybridSearch", "search-response.json", response);
    }
}
