using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Application;

public sealed class SeedRunnerTests
{
    private readonly HybridSearchFakes lab = new();
    private readonly List<int> committed = [];

    private async Task<string?> PrepareError() => (await lab.SeedRunner.PrepareAsync(CancellationToken.None)).Error?.Code;

    private async Task<LabError?> Load()
    {
        var plan = (await lab.SeedRunner.PrepareAsync(CancellationToken.None)).Value!;
        return await lab.SeedRunner.RunAsync(plan, committed.Add, CancellationToken.None);
    }

    [Fact]
    public async Task Prepare_RecordsNothing_WhenTheLoadingCannotStart()
    {
        lab.Database.Prepared = false;
        Assert.Equal("DATABASE_NOT_PREPARED", await PrepareError());

        lab.Database.Prepared = true;
        lab.CorpusReader.Result = CorpusLoadResult.Missing();
        Assert.Equal("CORPUS_MISSING", await PrepareError());

        lab.CorpusReader.Result = new CorpusLoadResult(lab.Corpus, null, null);
        lab.Ollama.DigestOfCall = _ => new(null, HybridSearchErrorCodes.ServiceUnavailable);
        Assert.Equal("EMBEDDING_SERVICE_UNAVAILABLE", await PrepareError());

        Assert.Null(lab.Collection.Recorded);
    }

    [Fact]
    public async Task Prepare_RefusesAnotherCorpusBeforeAskingOllama_AndAnotherModel()
    {
        lab.Loaded(count: 2);
        lab.CorpusReader.Result = new CorpusLoadResult(lab.Corpus with { Sha256 = "new-corpus" }, null, null);
        Assert.Equal("CORPUS_MISMATCH", await PrepareError());
        Assert.Equal(0, lab.Ollama.DigestCalls);

        lab.CorpusReader.Result = new CorpusLoadResult(lab.Corpus, null, null);
        lab.Ollama.DigestOfCall = _ => new("new-digest", null);
        Assert.Equal("EMBEDDING_MODEL_CHANGED", await PrepareError());
    }

    [Fact]
    public async Task Prepare_RecordsTheCollectionOnce_AndPlansThePassagesNotStored()
    {
        var first = (await lab.SeedRunner.PrepareAsync(CancellationToken.None)).Value!;
        Assert.Equal((5, 0), (first.Missing.Count, first.Stored));
        Assert.Equal(
            new CollectionResult(
                HybridSearchFakes.CorpusSha256, 5, lab.Options.Model, FakeHybridSearchOllamaClient.Digest, EmbeddingFormats.DocumentProfile),
            lab.Collection.Recorded);

        // The double refuses a second record, so this also checks that a later loading does not add one.
        lab.Passages.Store(lab.Corpus.Passages.Take(2), HybridSearchFakes.CorpusSha256, FakeHybridSearchOllamaClient.Digest);
        var second = (await lab.SeedRunner.PrepareAsync(CancellationToken.None)).Value!;
        Assert.Equal(["c", "d", "e"], second.Missing.Select(passage => passage.SourceId));
        Assert.Equal(2, second.Stored);
    }

    [Fact]
    public async Task Run_EmbedsAndStoresInBatches()
    {
        Assert.Null(await Load());

        Assert.Equal([2, 2, 1], lab.Passages.BatchSizes);
        Assert.Equal([2, 4, 5], committed);
        Assert.Equal(lab.Corpus.Passages.Select(passage => passage.Content), lab.Ollama.EmbedCalls.SelectMany(call => call.Texts));
        Assert.All(lab.Ollama.EmbedCalls, call => Assert.Equal(lab.Options.SeedTimeout, call.Timeout));
        Assert.True((await lab.CollectionRunner.GetStoredAsync(CancellationToken.None)).Complete);
    }

    [Fact]
    public async Task Run_KeepsTheCommittedBatches_WhenALaterOneCannotBeEmbedded()
    {
        lab.Ollama.ErrorOfEmbedCall = call => call == 2 ? HybridSearchErrorCodes.Timeout : null;

        Assert.Equal("EMBEDDING_TIMEOUT", (await Load())?.Code);

        Assert.Equal([2], lab.Passages.BatchSizes);
        Assert.Equal([2], committed);
    }

    [Fact]
    public async Task Run_Stops_WhenTheModelChangesBetweenTwoBatches()
    {
        // Call 1 is the check before the loading and call 2 the one before the first batch.
        lab.Ollama.DigestOfCall = call => new(call <= 2 ? FakeHybridSearchOllamaClient.Digest : "new-digest", null);

        Assert.Equal("EMBEDDING_MODEL_CHANGED", (await Load())?.Code);

        Assert.Equal([2], lab.Passages.BatchSizes);
    }

    [Fact]
    public async Task Run_NeedsTheRecordOfTheLoading()
    {
        var plan = new SeedPlan(lab.Corpus, lab.Corpus.Passages, 0);

        await Assert.ThrowsAsync<InvalidOperationException>(() => lab.SeedRunner.RunAsync(plan, committed.Add, CancellationToken.None));

        Assert.Empty(lab.Passages.BatchSizes);
    }
}
