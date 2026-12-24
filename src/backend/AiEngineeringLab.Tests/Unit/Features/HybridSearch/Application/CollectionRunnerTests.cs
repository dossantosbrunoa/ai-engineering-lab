using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Application;

public sealed class CollectionRunnerTests
{
    private readonly HybridSearchFakes lab = new();

    private async Task<(IReadOnlyList<string> Ids, string? Unavailable)> UsableExamples()
    {
        var stored = await lab.CollectionRunner.GetStoredAsync(CancellationToken.None);
        var (examples, unavailable) = await lab.CollectionRunner.GetUsableExamplesAsync(lab.ExampleSearches.Result, stored, CancellationToken.None);
        return ([.. examples.Select(example => example.Id)], unavailable);
    }

    [Fact]
    public async Task GetComplete_ReturnsACollectionWithEveryExpectedPassage()
    {
        lab.Loaded();

        var complete = await lab.CollectionRunner.GetCompleteAsync(CancellationToken.None);

        Assert.Null(complete.Error);
        Assert.Equal((HybridSearchFakes.CorpusSha256, 5), (complete.Value!.CorpusSha256, complete.Value.StoredCount));
    }

    [Fact]
    public async Task GetComplete_SaysHowManyPassagesAreMissing()
    {
        lab.Loaded(count: 3);

        var error = (await lab.CollectionRunner.GetCompleteAsync(CancellationToken.None)).Error!;

        Assert.Equal("COLLECTION_INCOMPLETE", error.Code);
        Assert.Equal((3, 5), (error.Parameters!["stored"], error.Parameters["expected"]));
    }

    [Fact]
    public async Task GetComplete_TakesTheExpectedCountFromTheCorpus_WhenNoLoadingHasStarted()
    {
        var error = (await lab.CollectionRunner.GetCompleteAsync(CancellationToken.None)).Error!;
        Assert.Equal("COLLECTION_INCOMPLETE", error.Code);
        Assert.Equal((0, 5), (error.Parameters!["stored"], error.Parameters["expected"]));

        lab.CorpusReader.Result = CorpusLoadResult.Missing();
        Assert.Equal("CORPUS_MISSING", (await lab.CollectionRunner.GetCompleteAsync(CancellationToken.None)).Error?.Code);
    }

    [Fact]
    public async Task GetComplete_RefusesPassagesOfAnotherCorpus_AndPassagesWithoutARecord()
    {
        lab.Loaded(count: 4).Passages.Store([lab.Corpus.Passages[4]], "another-corpus", FakeHybridSearchOllamaClient.Digest);
        Assert.Equal("CORPUS_MISMATCH", (await lab.CollectionRunner.GetCompleteAsync(CancellationToken.None)).Error?.Code);

        lab.Collection.Recorded = null;
        Assert.Equal("CORPUS_MISMATCH", (await lab.CollectionRunner.GetCompleteAsync(CancellationToken.None)).Error?.Code);
    }

    [Fact]
    public async Task Examples_AreOfferedOnlyWithTheCompleteCollectionTheyWereJudgedFor()
    {
        Assert.Equal(ExampleSearchSet.CollectionNotReady, (await UsableExamples()).Unavailable);

        lab.Loaded();
        var (ids, unavailable) = await UsableExamples();
        Assert.Equal(["example-1"], ids);
        Assert.Null(unavailable);

        lab.ExampleSearches.Result = new ExampleLoadResult(lab.Examples with { CorpusSha256 = "another-corpus" }, null);
        Assert.Equal(ExampleSearchSet.CorpusMismatch, (await UsableExamples()).Unavailable);

        var unknown = lab.Examples.Examples[0] with { Judgments = [new JudgedPassage("not-stored", 2)] };
        lab.ExampleSearches.Result = new ExampleLoadResult(lab.Examples with { Examples = [unknown] }, null);
        Assert.Equal(ExampleSearchSet.UnknownPassage, (await UsableExamples()).Unavailable);

        lab.ExampleSearches.Result = new ExampleLoadResult(null, ExampleSearchSet.Invalid);
        Assert.Equal(ExampleSearchSet.Invalid, (await UsableExamples()).Unavailable);
    }
}
