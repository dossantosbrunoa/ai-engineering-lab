using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Application;

public sealed class IndexRunnerTests
{
    private readonly VectorSearchFakes lab = new();

    private async Task<bool> HnswIsReady() =>
        (await lab.IndexRunner.GetStatusAsync(CancellationToken.None)).Single(index => index.Method == VectorSearchMethods.Hnsw).Ready;

    [Fact]
    public async Task AnIndexBuiltForTheStoredRecords_IsReady_WithItsSettingsAndMeasurements()
    {
        lab.Loaded();

        var status = await lab.IndexRunner.GetStatusAsync(CancellationToken.None);

        Assert.Equal(["hnsw", "ivfflat"], status.Select(index => index.Method));
        Assert.All(status, index => Assert.True(index.Ready));
        Assert.Equal((16, 64, null), (status[0].M, status[0].EfConstruction, status[0].Lists));
        Assert.Equal((null, null, 4), (status[1].M, status[1].EfConstruction, status[1].Lists));
        Assert.All(status, index => Assert.Equal(
            (FakeVectorIndexBuildsRepository.SizeBytes, FakeVectorIndexBuildsRepository.Milliseconds, 5),
            (index.SizeBytes, index.BuildMilliseconds, index.RecordCountAtBuild)));
    }

    [Fact]
    public async Task AnIndexIsNotReady_WhenItIsMissing_NotRecorded_OrBuiltForAnotherSizeOrOtherSettings()
    {
        lab.Records.Store(lab.Corpus, 5, "digest");
        Assert.False(await HnswIsReady());

        lab.IndexBuilds.Indexes.Add("hnsw"); // it exists, but no build was recorded
        Assert.False(await HnswIsReady());

        var current = VectorIndex.For("hnsw", 5);
        lab.IndexBuilds.Add(current with { RecordCount = 4 });
        Assert.False(await HnswIsReady());

        lab.IndexBuilds.Add(current with { M = 8 });
        Assert.False(await HnswIsReady());

        lab.IndexBuilds.Add(current);
        Assert.True(await HnswIsReady());

        lab.IndexBuilds.Indexes.Remove("hnsw"); // recorded, but PostgreSQL no longer has it
        Assert.False(await HnswIsReady());
    }

    [Fact]
    public async Task BuildPending_BuildsOnlyWhatIsNotReady_AndSaysWhichOneStarts()
    {
        lab.Records.Store(lab.Corpus, 5, "digest");
        lab.IndexBuilds.Add(VectorIndex.For("hnsw", 5));
        var started = new List<string>();
        var timeout = TimeSpan.FromMinutes(3);

        Assert.Equal(["ivfflat"], await lab.IndexRunner.BuildPendingAsync(started.Add, timeout, CancellationToken.None));
        Assert.Empty(await lab.IndexRunner.BuildPendingAsync(started.Add, timeout, CancellationToken.None));

        Assert.Equal(["ivfflat"], started);
        Assert.Equal([("ivfflat", 5, timeout)], lab.IndexBuilds.Builds);
    }
}
