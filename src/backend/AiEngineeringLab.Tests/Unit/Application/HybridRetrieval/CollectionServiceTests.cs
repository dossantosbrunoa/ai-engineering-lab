using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Domain.HybridSearch;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Application.HybridRetrieval;

public sealed class CollectionServiceTests
{
    private readonly HybridSearchFakes lab = new();

    [Fact]
    public async Task GetComplete_ReturnsACollectionWithEveryExpectedPassage()
    {
        lab.Loaded();

        var complete = await lab.CollectionService.GetCompleteAsync(CancellationToken.None);

        Assert.Null(complete.Error);
        Assert.Equal((HybridSearchFakes.CorpusSha256, 5), (complete.Value!.CorpusSha256, complete.Value.StoredCount));
    }

    [Fact]
    public async Task GetComplete_SaysHowManyPassagesAreMissing()
    {
        lab.Loaded(count: 3);

        var error = (await lab.CollectionService.GetCompleteAsync(CancellationToken.None)).Error!;

        Assert.Equal("COLLECTION_INCOMPLETE", error.Code);
        Assert.Equal((3, 5), (error.Parameters!["stored"], error.Parameters["expected"]));
    }

    [Fact]
    public async Task GetComplete_TakesTheExpectedCountFromTheCorpus_WhenNoLoadingHasStarted()
    {
        var error = (await lab.CollectionService.GetCompleteAsync(CancellationToken.None)).Error!;
        Assert.Equal("COLLECTION_INCOMPLETE", error.Code);
        Assert.Equal((0, 5), (error.Parameters!["stored"], error.Parameters["expected"]));

        lab.CorpusReader.Result = CorpusLoadResult.Missing();
        Assert.Equal("CORPUS_MISSING", (await lab.CollectionService.GetCompleteAsync(CancellationToken.None)).Error?.Code);
    }

    [Fact]
    public async Task GetComplete_RefusesPassagesOfAnotherCorpus_AndPassagesWithoutARecord()
    {
        lab.Loaded(count: 4).Passages.Store([lab.Corpus.Passages[4]], "another-corpus", FakeHybridSearchOllamaClient.Digest);
        Assert.Equal("CORPUS_MISMATCH", (await lab.CollectionService.GetCompleteAsync(CancellationToken.None)).Error?.Code);

        lab.Collection.Recorded = null;
        Assert.Equal("CORPUS_MISMATCH", (await lab.CollectionService.GetCompleteAsync(CancellationToken.None)).Error?.Code);
    }
}
