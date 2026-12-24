using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;
using AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Application;

public sealed class StatusRunnerTests
{
    private readonly VectorSearchFakes lab = new VectorSearchFakes().Loaded();

    [Fact]
    public async Task AnUnreachableDatabase_IsPartOfTheAnswer_WithTheCorpusStillDescribed()
    {
        lab.Database.Reachable = false;

        var status = await lab.StatusRunner.GetAsync(CancellationToken.None);

        Assert.False(status.DatabaseReachable);
        Assert.False(status.DatabasePrepared);
        Assert.Equal((true, 5), (status.Corpus.Available, status.Corpus.Count));
        Assert.All(status.Indexes, index => Assert.False(index.Ready));
    }

    [Fact]
    public async Task PrepareDatabase_EndsWithTheNewStatus()
    {
        lab.Database.Prepared = false;
        var before = await lab.StatusRunner.GetAsync(CancellationToken.None);
        Assert.Equal((true, false, 0), (before.DatabaseReachable, before.DatabasePrepared, before.SeedRecords));

        var after = await lab.StatusRunner.PrepareDatabaseAsync(CancellationToken.None);

        Assert.Equal((true, true, 5), (after.DatabaseReachable, after.DatabasePrepared, after.SeedRecords));
    }

    [Fact]
    public async Task ALoadedCollection_CountsItsPassages_AndHasItsIndexesReady()
    {
        var status = await lab.StatusRunner.GetAsync(CancellationToken.None);

        Assert.Equal((5, 5, false), (status.SeedRecords, status.SeedRecordsInTarget, status.StoredCorpusMismatch));
        Assert.Equal(FakeVectorSearchOllamaClient.Digest, status.StoredModelDigest);
        Assert.All(status.Indexes, index => Assert.True(index.Ready));
    }

    [Fact]
    public async Task PassagesOfAnotherCorpus_AreAMismatch_AndDoNotCountForTheCurrentOne()
    {
        lab.CorpusReader.Result = new CorpusLoadResult(lab.Corpus with { Sha256 = "new-corpus" }, null, null);

        var status = await lab.StatusRunner.GetAsync(CancellationToken.None);

        Assert.Equal((5, 0, true), (status.SeedRecords, status.SeedRecordsInTarget, status.StoredCorpusMismatch));
    }

    [Fact]
    public async Task WithoutTheCorpusFiles_EveryStoredPassageCounts()
    {
        lab.CorpusReader.Result = CorpusLoadResult.Missing();

        var status = await lab.StatusRunner.GetAsync(CancellationToken.None);

        Assert.Equal((false, "CORPUS_MISSING"), (status.Corpus.Available, status.Corpus.ErrorCode));
        Assert.Equal((5, 5, false), (status.SeedRecords, status.SeedRecordsInTarget, status.StoredCorpusMismatch));
    }
}
