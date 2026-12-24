using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Application;

public sealed class StatusRunnerTests
{
    private readonly HybridSearchFakes lab = new HybridSearchFakes().Loaded();

    [Fact]
    public async Task AnUnreachableDatabase_IsPartOfTheAnswer_WithTheCorpusStillDescribed()
    {
        lab.Database.Reachable = false;

        var status = await lab.StatusRunner.GetAsync(CancellationToken.None);

        Assert.False(status.DatabaseReachable);
        Assert.False(status.DatabasePrepared);
        Assert.Equal((true, 5), (status.Corpus.Available, status.Corpus.Count));
        Assert.Empty(status.Examples);
        Assert.Equal(ExampleSearchSet.CollectionNotReady, status.ExamplesUnavailable);
    }

    [Fact]
    public async Task PrepareDatabase_EndsWithTheNewStatus()
    {
        lab.Database.Prepared = false;
        var before = await lab.StatusRunner.GetAsync(CancellationToken.None);
        Assert.Equal((true, false, 0), (before.DatabaseReachable, before.DatabasePrepared, before.Collection.StoredCount));

        var after = await lab.StatusRunner.PrepareDatabaseAsync(CancellationToken.None);

        Assert.Equal((true, true, 5), (after.DatabaseReachable, after.DatabasePrepared, after.Collection.StoredCount));
    }

    [Fact]
    public async Task ACompleteCollection_IsDescribed_WithItsExamples()
    {
        var status = await lab.StatusRunner.GetAsync(CancellationToken.None);

        Assert.Equal((5, 5, false), (status.Collection.ExpectedCount, status.Collection.StoredCount, status.StoredCorpusMismatch));
        Assert.Equal(FakeHybridSearchOllamaClient.Digest, status.Collection.ModelDigest);
        Assert.Equal("example-1", Assert.Single(status.Examples).Id);
        Assert.Null(status.ExamplesUnavailable);
    }

    [Fact]
    public async Task AnotherCorpus_IsAMismatch_ButMissingFilesAreNot()
    {
        lab.CorpusReader.Result = new CorpusLoadResult(lab.Corpus with { Sha256 = "new-corpus" }, null, null);
        Assert.True((await lab.StatusRunner.GetAsync(CancellationToken.None)).StoredCorpusMismatch);

        lab.CorpusReader.Result = CorpusLoadResult.Missing();
        var status = await lab.StatusRunner.GetAsync(CancellationToken.None);
        Assert.Equal((false, "CORPUS_MISSING"), (status.Corpus.Available, status.Corpus.ErrorCode));
        Assert.False(status.StoredCorpusMismatch);
    }
}
