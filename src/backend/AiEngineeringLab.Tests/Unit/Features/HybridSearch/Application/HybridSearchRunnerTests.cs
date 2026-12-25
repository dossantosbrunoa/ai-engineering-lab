using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Api.Features.HybridSearch.Endpoints;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Application;

public sealed class HybridSearchRunnerTests
{
    private readonly HybridSearchFakes lab = new HybridSearchFakes().Loaded();

    public HybridSearchRunnerTests() => lab.Passages.Nearest = ["c", "a", "b", "d", "e"];

    private async Task<string?> Error() => (await lab.SearchRunner.SearchAsync(new SearchRequest("red planet", 2), CancellationToken.None)).Error?.Code;

    private async Task<SearchResponse> Search(string text, int k) =>
        (await lab.SearchRunner.SearchAsync(new SearchRequest(text, k), CancellationToken.None)).Value!;

    [Fact]
    public async Task ASearchThatCannotRun_IsRefusedBeforeAskingOllama()
    {
        lab.Database.Prepared = false;
        Assert.Equal("DATABASE_NOT_PREPARED", await Error());

        lab.Database.Prepared = true;
        lab.Passages.Stored.RemoveAt(0);
        Assert.Equal("COLLECTION_INCOMPLETE", await Error());

        Assert.Equal(0, lab.Ollama.DigestCalls);
        Assert.Empty(lab.Ollama.EmbedCalls);
    }

    [Fact]
    public async Task AnotherModel_OrAFailedEmbedding_FailsTheWholeSearch()
    {
        lab.Ollama.DigestOfCall = _ => new("new-digest", null);
        Assert.Equal("EMBEDDING_MODEL_CHANGED", await Error());
        Assert.Empty(lab.Ollama.EmbedCalls);

        lab.Ollama.DigestOfCall = _ => new(FakeHybridSearchOllamaClient.Digest, null);
        lab.Ollama.ErrorOfEmbedCall = _ => HybridSearchErrorCodes.Timeout;
        Assert.Equal("EMBEDDING_TIMEOUT", await Error());
        Assert.Null(lab.Passages.NearestLimit);
    }

    [Fact]
    public async Task TheThreeLists_ComeFromTheSamePassages_AndTheHybridOneKeepsBothPositions()
    {
        var response = await Search("red planet", 2);

        // Only "a" has both words, so it is the first of the lexical list; the vector list is the one of the double.
        Assert.Equal((2, 5), (response.K, response.Passages));
        Assert.Equal("a", response.Lexical.Results[0].SourceId);
        Assert.Equal(["red", "planet"], response.Lexical.Results[0].MatchedWords);
        Assert.Equal([(1, "c"), (2, "a")], response.Vector.Results.Select(item => (item.Rank, item.SourceId)));

        // "a" is first and second: 1/61 + 1/62, more than any other passage.
        var best = response.Hybrid.Results[0];
        Assert.Equal(("a", 1, 2), (best.SourceId, best.LexicalRank, best.VectorRank));
        Assert.Equal(1.0 / 61 + 1.0 / 62, best.RrfScore, 12);
        Assert.Equal(2, response.Hybrid.Results.Count);
    }

    [Fact]
    public async Task TheVectorSearch_ReadsAtLeastTheCandidatesOfTheFusion()
    {
        await Search("red planet", 2);

        Assert.Equal(ReciprocalRankFusion.Candidates, lab.Passages.NearestLimit);
        Assert.Equal(["red planet"], Assert.Single(lab.Ollama.EmbedCalls).Texts);
    }

    [Fact]
    public async Task OnlyTheExactTextOfAnExample_IsEvaluated()
    {
        var evaluation = (await Search("red planet", 2)).Evaluation!;
        Assert.Equal("example-1", evaluation.ExampleId);
        Assert.Equal(3, evaluation.Measures.Count);

        Assert.Null((await Search("Red planet", 2)).Evaluation);
    }

    [Fact]
    public async Task UnusableExamples_NeverFailTheSearch()
    {
        lab.ExampleSearches.Result = new ExampleLoadResult(null, ExampleSearchSet.Missing);

        var response = await Search("red planet", 2);

        Assert.Equal(ExampleSearchSet.Missing, response.ExamplesUnavailable);
        Assert.Null(response.Evaluation);
        Assert.NotEmpty(response.Hybrid.Results);
    }

    [Fact]
    public async Task TheSteps_RunInTheOrderThatTheMeasuredTimesDescribe()
    {
        await Search("red planet", 2);

        Assert.Equal(["prepared", "collection", "digest", "read all", "embed", "nearest"], lab.Journal.Calls);
    }

    [Fact]
    public async Task EachTime_MeasuresItsOwnStep_AndNoneIncludesTheCheckOfTheModel()
    {
        var slow = TimeSpan.FromMilliseconds(100);
        foreach (var step in new[] { "read all", "embed", "nearest" }) lab.Journal.Delays[step] = slow;
        lab.Journal.Delays["digest"] = TimeSpan.FromSeconds(1);

        var timings = (await Search("red planet", 2)).Timings;

        // A timer can end a little early, so the lower limit is below the delay.
        Assert.All([timings.Lexical, timings.Embedding, timings.Vector], time => Assert.InRange(time, 70, 900));
        Assert.InRange(timings.Fusion, 0, 70);
    }
}
