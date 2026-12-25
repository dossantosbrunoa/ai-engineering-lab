using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Application;

public sealed class SeedRunnerTests
{
    private readonly VectorSearchFakes lab = new();
    private readonly List<int> committed = [];
    private readonly List<string> indexing = [];

    private async Task<string?> PrepareError() => (await lab.SeedRunner.PrepareAsync(CancellationToken.None)).Error?.Code;

    private async Task<LabError?> Load()
    {
        var plan = (await lab.SeedRunner.PrepareAsync(CancellationToken.None)).Value!;
        return await lab.SeedRunner.RunAsync(plan, committed.Add, indexing.Add, CancellationToken.None);
    }

    [Fact]
    public async Task Prepare_RefusesADatabaseThatIsNotPrepared_AndAnUnusableCorpus()
    {
        lab.Database.Prepared = false;
        Assert.Equal("DATABASE_NOT_PREPARED", await PrepareError());

        lab.Database.Prepared = true;
        lab.CorpusReader.Result = CorpusLoadResult.Missing();
        Assert.Equal("CORPUS_MISSING", await PrepareError());
    }

    [Fact]
    public async Task Prepare_RefusesPassagesOfAnotherCorpus_BeforeAskingOllama()
    {
        lab.Records.Store(lab.Corpus, 2, FakeVectorSearchOllamaClient.Digest, corpusSha256: "another-corpus");

        Assert.Equal("CORPUS_MISMATCH", await PrepareError());
        Assert.Equal(0, lab.Ollama.DigestCalls);
    }

    [Fact]
    public async Task Prepare_RefusesAModelThatIsMissing_OrDifferentFromTheStoredOne()
    {
        lab.Records.Store(lab.Corpus, 2, "old-digest");
        Assert.Equal("EMBEDDING_MODEL_CHANGED", await PrepareError());

        lab.Ollama.DigestOfCall = _ => new(null, VectorSearchErrorCodes.ModelNotAvailable);
        Assert.Equal("EMBEDDING_MODEL_NOT_AVAILABLE", await PrepareError());
    }

    [Fact]
    public async Task Prepare_PlansOnlyThePassagesThatAreNotStored_InCorpusOrder()
    {
        lab.Records.Store(lab.Corpus, 2, FakeVectorSearchOllamaClient.Digest);

        var plan = (await lab.SeedRunner.PrepareAsync(CancellationToken.None)).Value!;

        Assert.Equal((5, 2), (plan.TargetSize, plan.Stored));
        Assert.Equal(["en:3", "en:4", "en:5"], plan.Missing.Select(passage => passage.SourceId));
    }

    [Fact]
    public async Task Run_StoresInBatches_DropsTheIndexesOnlyInTheFirst_AndBuildsThemAtTheEnd()
    {
        Assert.Null(await Load());

        Assert.Equal([(2, true), (2, false), (1, false)], lab.Records.Batches);
        Assert.Equal([2, 4, 5], committed);
        Assert.Equal(lab.Corpus.Passages.Select(passage => passage.Content), lab.Ollama.EmbedCalls.SelectMany(call => call.Texts));
        Assert.All(lab.Ollama.EmbedCalls, call => Assert.Equal(lab.Options.SeedTimeout, call.Timeout));
        Assert.Equal(["hnsw", "ivfflat"], indexing);
        Assert.Equal([("hnsw", 5, lab.Options.IndexBuildTimeout), ("ivfflat", 5, lab.Options.IndexBuildTimeout)], lab.IndexBuilds.Builds);
    }

    [Fact]
    public async Task Run_KeepsTheCommittedBatches_WhenALaterOneCannotBeEmbedded()
    {
        lab.Ollama.ErrorOfEmbedCall = call => call == 2 ? VectorSearchErrorCodes.Timeout : null;

        Assert.Equal("EMBEDDING_TIMEOUT", (await Load())?.Code);

        Assert.Equal(2, lab.Records.Stored.Count);
        Assert.Equal([2], committed);
        Assert.Empty(lab.IndexBuilds.Builds);
    }

    [Fact]
    public async Task Run_KeepsTheIndexes_WhenTheFirstBatchCannotBeEmbedded()
    {
        lab.Records.Store(lab.Corpus, 4, FakeVectorSearchOllamaClient.Digest);
        lab.IndexBuilds.Add(VectorIndex.For("hnsw", 4));
        lab.Ollama.ErrorOfEmbedCall = _ => VectorSearchErrorCodes.ServiceUnavailable;

        Assert.Equal("EMBEDDING_SERVICE_UNAVAILABLE", (await Load())?.Code);

        Assert.Empty(lab.Records.Batches);
        Assert.Contains("hnsw", lab.IndexBuilds.Indexes);
    }

    [Fact]
    public async Task Run_Stops_WhenTheModelChangesBetweenTwoBatches()
    {
        // Call 1 is the check before the loading and call 2 the one before the first batch.
        lab.Ollama.DigestOfCall = call => new(call <= 2 ? FakeVectorSearchOllamaClient.Digest : "new-digest", null);

        Assert.Equal("EMBEDDING_MODEL_CHANGED", (await Load())?.Code);

        Assert.Equal([(2, true)], lab.Records.Batches);
        Assert.Single(lab.Ollama.EmbedCalls);
    }

    [Fact]
    public async Task Run_OnlyBuildsThePendingIndexes_WhenEveryPassageIsStored()
    {
        lab.Loaded().IndexBuilds.Indexes.Remove("ivfflat");

        Assert.Null(await Load());

        Assert.Empty(lab.Ollama.EmbedCalls);
        Assert.Equal(["ivfflat"], indexing);
    }
}
