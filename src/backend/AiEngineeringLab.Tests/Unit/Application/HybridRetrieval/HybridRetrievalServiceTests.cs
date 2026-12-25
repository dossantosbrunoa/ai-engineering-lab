using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Domain.HybridSearch;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Application.HybridRetrieval;

public sealed class HybridRetrievalServiceTests
{
    private readonly HybridSearchFakes lab = new HybridSearchFakes().Loaded();

    public HybridRetrievalServiceTests() => lab.Passages.Nearest = ["c", "a", "b", "d", "e"];

    private async Task<string?> Error() => (await lab.RetrievalService.SearchAsync("red planet", CancellationToken.None)).Error?.Code;

    private async Task<RetrievalResult> Search(string text) => (await lab.RetrievalService.SearchAsync(text, CancellationToken.None)).Value!;

    [Fact]
    public async Task TheResult_HasWholePassagesAndCompleteLists()
    {
        var result = await Search("red planet");

        Assert.Equal((5, 5), (result.Passages, result.Collection.StoredCount));
        // "a" has both words, "b" and "c" one each; "d" and "e" have none.
        Assert.Equal(["a", "b", "c"], result.Lexical.Ranked.Select(item => item.Passage.SourceId).Order());
        Assert.Equal(["c", "a", "b", "d", "e"], result.Vector.Select(item => item.Passage.SourceId));
        Assert.Equal(["a", "b", "c", "d", "e"], result.Hybrid.Select(item => item.Passage.SourceId).Order());
        Assert.Equal(("a", "red planet"), (result.Hybrid[0].Passage.SourceId, result.Hybrid[0].Passage.Content));
    }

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
        lab.Ollama.ErrorOfEmbedCall = _ => HybridRetrievalErrorCodes.Timeout;
        Assert.Equal("EMBEDDING_TIMEOUT", await Error());
        Assert.Null(lab.Passages.NearestLimit);
    }

    [Fact]
    public async Task TheVectorSearch_ReadsAtLeastTheCandidatesOfTheFusion()
    {
        await Search("red planet");

        Assert.Equal(ReciprocalRankFusion.Candidates, lab.Passages.NearestLimit);
        Assert.Equal(["red planet"], Assert.Single(lab.Ollama.EmbedCalls).Texts);
    }

    [Fact]
    public async Task TheSteps_RunInTheOrderThatTheMeasuredTimesDescribe()
    {
        await Search("red planet");

        Assert.Equal(["prepared", "collection", "digest", "read all", "embed", "nearest"], lab.Journal.Calls);
    }

    [Fact]
    public async Task EachTime_MeasuresItsOwnStep_AndNoneIncludesTheCheckOfTheModel()
    {
        var slow = TimeSpan.FromMilliseconds(100);
        foreach (var step in new[] { "read all", "embed", "nearest" }) lab.Journal.Delays[step] = slow;
        lab.Journal.Delays["digest"] = TimeSpan.FromSeconds(1);

        var timings = (await Search("red planet")).Timings;

        // A timer can end a little early, so the lower limit is below the delay.
        Assert.All([timings.Lexical, timings.Embedding, timings.Vector], time => Assert.InRange(time, 70, 900));
        Assert.InRange(timings.Fusion, 0, 70);
    }
}
