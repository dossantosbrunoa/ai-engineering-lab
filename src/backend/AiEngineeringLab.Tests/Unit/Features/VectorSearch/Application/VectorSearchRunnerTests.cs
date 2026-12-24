using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Endpoints;
using AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Application;

public sealed class VectorSearchRunnerTests
{
    private readonly VectorSearchFakes lab = new VectorSearchFakes().Loaded();

    private static SearchRequest Request(int k = 2, int? probes = null, params string[] methods) => new("search text", k, methods, null, probes);

    private static SearchRun Run(string method, string methodUsed, params (long Id, double Distance)[] found) => new(
        method, methodUsed, [.. found.Select(item => new Neighbor(item.Id, "seed", $"text {item.Id}", null, item.Distance))], [3, 1, 2]);

    private async Task<string?> Error(SearchRequest request) => (await lab.SearchRunner.SearchAsync(request, CancellationToken.None)).Error?.Code;

    [Fact]
    public async Task ASearchThatCannotRun_IsRefusedBeforeAskingOllama()
    {
        lab.Database.Prepared = false;
        Assert.Equal("DATABASE_NOT_PREPARED", await Error(Request(methods: "exact")));

        lab.Database.Prepared = true;
        Assert.Equal("NOT_ENOUGH_RECORDS", await Error(Request(k: 6, methods: "exact")));
        Assert.Equal("PROBES_OUT_OF_RANGE", await Error(Request(probes: 5, methods: "ivfflat"))); // the index has 4 lists

        lab.IndexBuilds.Indexes.Remove("hnsw");
        Assert.Equal("INDEX_NOT_READY", await Error(Request(methods: ["exact", "hnsw"])));

        Assert.Equal(0, lab.Ollama.DigestCalls);
        Assert.Empty(lab.Ollama.EmbedCalls);
    }

    [Fact]
    public async Task AnotherModel_OrAFailedEmbedding_StopsBeforeSearching()
    {
        lab.Ollama.ErrorOfEmbedCall = _ => VectorSearchErrorCodes.InvalidResponse;
        Assert.Equal("INVALID_EMBEDDING_RESPONSE", await Error(Request(methods: "exact")));
        Assert.Single(lab.Ollama.EmbedCalls);

        lab.Records.ModelDigest = "old-digest";
        Assert.Equal("EMBEDDING_MODEL_CHANGED", await Error(Request(methods: "exact")));
        Assert.Single(lab.Ollama.EmbedCalls); // no second embedding

        Assert.Empty(lab.Records.Searches);
    }

    [Fact]
    public async Task EachMethod_IsComparedWithAnUntimedExactSearchOfOneMoreNeighbor()
    {
        lab.Records.Runs["exact"] = Run("exact", SearchRun.SequentialScan, (1, 0.1), (2, 0.2), (3, 0.3));
        lab.Records.Runs["hnsw"] = Run("hnsw", SearchRun.HnswIndex, (1, 0.1), (3, 0.3));

        var response = (await lab.SearchRunner.SearchAsync(Request(methods: "hnsw"), CancellationToken.None)).Value!;

        Assert.Equal([("exact", 3, 0, 40, 1), ("hnsw", 2, SearchRun.TimedRuns, 40, 1)], lab.Records.Searches);
        Assert.Equal((2, 5), (response.K, response.Records));
        Assert.Equal([(1, 1L), (2, 2L)], response.ExactNeighbors.Select(item => (item.Rank, item.Id)));

        var hnsw = Assert.Single(response.Methods);
        Assert.Equal([(1, 1L), (2, 3L)], hnsw.Results.Select(item => (item.Rank, item.Id)));
        Assert.Equal((0.5, 2d, false), (hnsw.Recall, hnsw.MedianMilliseconds, hnsw.BoundaryTie));
        Assert.Equal([2L], hnsw.MissedExactIds);
        Assert.Equal(new Dictionary<string, int> { ["efSearch"] = 40, ["m"] = 16, ["efConstruction"] = 64 }, hnsw.Settings);
    }

    [Fact]
    public async Task ATieAtTheBoundary_IsReportedOnlyForAnApproximateMethod()
    {
        lab.Records.Runs["exact"] = Run("exact", SearchRun.SequentialScan, (1, 0.1), (2, 0.2), (3, 0.2));
        lab.Records.Runs["ivfflat"] = Run("ivfflat", SearchRun.IvfflatIndex, (1, 0.1), (3, 0.2));

        var response = (await lab.SearchRunner.SearchAsync(Request(methods: ["exact", "ivfflat"]), CancellationToken.None)).Value!;

        Assert.Equal([false, true], response.Methods.Select(method => method.BoundaryTie));
        Assert.Equal([null, 0.5], response.Methods.Select(method => method.Recall));
        Assert.Equal(new Dictionary<string, int> { ["probes"] = 1, ["lists"] = 4 }, response.Methods[1].Settings);
    }

    [Fact]
    public async Task ASearchThatDidNotUseItsIndex_HasNoRecall()
    {
        lab.Records.Runs["exact"] = Run("exact", SearchRun.SequentialScan, (1, 0.1), (2, 0.2), (3, 0.3));
        lab.Records.Runs["hnsw"] = Run("hnsw", SearchRun.SequentialScan, (1, 0.1), (2, 0.2));

        var response = (await lab.SearchRunner.SearchAsync(Request(methods: "hnsw"), CancellationToken.None)).Value!;

        var hnsw = Assert.Single(response.Methods);
        Assert.False(hnsw.PlanMatches);
        Assert.Null(hnsw.Recall);
    }
}
