using AiEngineeringLab.Application.UseCases.VectorSearch;
using AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

namespace AiEngineeringLab.Tests.Unit.Application.UseCases.VectorSearch;

public sealed class StatusUseCaseTests
{
    private readonly VectorSearchFakes lab = new VectorSearchFakes().Loaded();

    [Fact]
    public async Task AnUnreachableDatabase_IsPartOfTheAnswer_WithTheCorpusStillDescribed()
    {
        lab.Database.Reachable = false;

        var status = await lab.StatusUseCase.GetAsync(CancellationToken.None);

        Assert.False(status.DatabaseReachable);
        Assert.False(status.DatabasePrepared);
        Assert.Equal((true, 5), (status.Corpus.Corpus is not null, status.Corpus.Corpus?.Passages.Count));
        Assert.All(status.Indexes, index => Assert.False(index.Ready));
    }

    [Fact]
    public async Task PrepareDatabase_EndsWithTheNewStatus()
    {
        lab.Database.Prepared = false;
        var before = await lab.StatusUseCase.GetAsync(CancellationToken.None);
        Assert.Equal((true, false, 0), (before.DatabaseReachable, before.DatabasePrepared, before.SeedRecords));

        var after = await lab.StatusUseCase.PrepareDatabaseAsync(CancellationToken.None);

        Assert.Equal((true, true, 5), (after.DatabaseReachable, after.DatabasePrepared, after.SeedRecords));
    }

    [Fact]
    public async Task ALoadedCollection_CountsItsPassages_AndHasItsIndexesReady()
    {
        var status = await lab.StatusUseCase.GetAsync(CancellationToken.None);

        Assert.Equal((5, 5, false), (status.SeedRecords, status.SeedRecordsInTarget, status.StoredCorpusMismatch));
        Assert.Equal(FakeVectorSearchOllamaClient.Digest, status.StoredModelDigest);
        Assert.All(status.Indexes, index => Assert.True(index.Ready));
    }

    [Fact]
    public async Task PassagesOfAnotherCorpus_AreAMismatch_AndDoNotCountForTheCurrentOne()
    {
        lab.CorpusReader.Result = new CorpusLoadResult(lab.Corpus with { Sha256 = "new-corpus" }, null, null);

        var status = await lab.StatusUseCase.GetAsync(CancellationToken.None);

        Assert.Equal((5, 0, true), (status.SeedRecords, status.SeedRecordsInTarget, status.StoredCorpusMismatch));
    }

    [Fact]
    public async Task WithoutTheCorpusFiles_EveryStoredPassageCounts()
    {
        lab.CorpusReader.Result = CorpusLoadResult.Missing();

        var status = await lab.StatusUseCase.GetAsync(CancellationToken.None);

        Assert.Equal((false, "CORPUS_MISSING"), (status.Corpus.Corpus is not null, status.Corpus.ErrorCode));
        Assert.Equal((5, 5, false), (status.SeedRecords, status.SeedRecordsInTarget, status.StoredCorpusMismatch));
    }
}
