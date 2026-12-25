using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace AiEngineeringLab.Tests.Integration.Features.VectorSearch;

/// <summary>
/// The whole JSON of LAB-004's successful responses, with every external resource replaced by a double. It runs in CI,
/// unlike the PostgreSQL tests.
/// </summary>
public sealed class VectorSearchContractTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly VectorSearchFakes lab = new VectorSearchFakes().Loaded();

    private async Task<JsonNode> Post(string path, object body)
    {
        using var client = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IVectorSearchDatabase>(lab.Database);
            services.AddSingleton<IVectorRecordsRepository>(lab.Records);
            services.AddSingleton<IVectorIndexBuildsRepository>(lab.IndexBuilds);
            services.AddSingleton<ICorpusReader>(lab.CorpusReader);
            services.AddSingleton<IVectorSearchOllamaClient>(lab.Ollama);
        })).CreateClient();
        using var response = await client.PostAsJsonAsync("/api/labs/vector-search/" + path, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
    }

    private SearchRun Run(string method, string methodUsed, params int[] numbers) => new(
        method, methodUsed,
        [.. numbers.Select(number => new Neighbor(
            number, "seed", $"Passage {number}", number == 5 ? null : lab.Corpus.Passages[number - 1].Source, number * 0.1))],
        method == VectorSearchMethods.Exact ? [2, 1, 3, 5, 4] : [0.5, 0.25, 0.75, 1.5, 1]);

    [Fact]
    public async Task Status_OfALoadedCollection()
    {
        JsonSnapshot.AssertMatches("VectorSearch", "status-response.json", await Post("status", new { }));
    }

    [Fact]
    public async Task Search_WithTheThreeMethods()
    {
        lab.Records.Runs["exact"] = Run("exact", SearchRun.SequentialScan, 1, 2, 3, 4, 5);
        lab.Records.Runs["hnsw"] = Run("hnsw", SearchRun.HnswIndex, 1, 2, 4);
        lab.Records.Runs["ivfflat"] = Run("ivfflat", SearchRun.SequentialScan, 1, 2, 3, 4, 5);

        JsonSnapshot.AssertMatches("VectorSearch", "search-response.json", await Post(
            "search", new { text = "search text", k = 5, methods = new[] { "exact", "hnsw", "ivfflat" }, efSearch = 50, probes = 2 }));
    }
}
