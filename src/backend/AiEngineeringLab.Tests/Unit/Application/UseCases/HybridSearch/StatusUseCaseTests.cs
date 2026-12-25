using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Application.UseCases.HybridSearch;
using AiEngineeringLab.Domain.HybridSearch;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Application.UseCases.HybridSearch;

public sealed class StatusUseCaseTests
{
    private readonly HybridSearchFakes lab = new HybridSearchFakes().Loaded();

    [Fact]
    public async Task AnUnreachableDatabase_IsPartOfTheAnswer_WithTheCorpusStillDescribed()
    {
        lab.Database.Reachable = false;

        var status = await lab.StatusUseCase.GetAsync(CancellationToken.None);

        Assert.False(status.DatabaseReachable);
        Assert.False(status.DatabasePrepared);
        Assert.Equal((true, 5), (status.Corpus.Corpus is not null, status.Corpus.Corpus?.Passages.Count));
        Assert.Empty(status.Examples);
        Assert.Equal(ExampleSearchSet.CollectionNotReady, status.ExamplesUnavailable);
    }

    [Fact]
    public async Task PrepareDatabase_EndsWithTheNewStatus()
    {
        lab.Database.Prepared = false;
        var before = await lab.StatusUseCase.GetAsync(CancellationToken.None);
        Assert.Equal((true, false, null), (before.DatabaseReachable, before.DatabasePrepared, before.Collection));

        var after = await lab.StatusUseCase.PrepareDatabaseAsync(CancellationToken.None);

        Assert.Equal((true, true, 5), (after.DatabaseReachable, after.DatabasePrepared, after.Collection?.StoredCount));
    }

    [Fact]
    public async Task ACompleteCollection_IsDescribed_WithItsExamples()
    {
        var status = await lab.StatusUseCase.GetAsync(CancellationToken.None);

        Assert.Equal((5, 5, false), (status.Collection?.ExpectedCount, status.Collection?.StoredCount, status.StoredCorpusMismatch));
        Assert.Equal(FakeHybridSearchOllamaClient.Digest, status.Collection?.ModelDigest);
        Assert.Equal("example-1", Assert.Single(status.Examples).Id);
        Assert.Null(status.ExamplesUnavailable);
    }

    [Fact]
    public async Task AnotherCorpus_IsAMismatch_ButMissingFilesAreNot()
    {
        lab.CorpusReader.Result = new CorpusLoadResult(lab.Corpus with { Sha256 = "new-corpus" }, null, null);
        Assert.True((await lab.StatusUseCase.GetAsync(CancellationToken.None)).StoredCorpusMismatch);

        lab.CorpusReader.Result = CorpusLoadResult.Missing();
        var status = await lab.StatusUseCase.GetAsync(CancellationToken.None);
        Assert.Equal((false, "CORPUS_MISSING"), (status.Corpus.Corpus is not null, status.Corpus.ErrorCode));
        Assert.False(status.StoredCorpusMismatch);
    }
}
