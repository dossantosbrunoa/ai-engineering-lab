using AiEngineeringLab.Api.Features.VectorSearch.Application;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

/// <summary>
/// LAB-004's runners with every external resource replaced by a double, for tests with no database, Ollama or files.
/// The corpus has five passages and the loading takes two at a time.
/// </summary>
public sealed class VectorSearchFakes
{
    public const string CorpusSha256 = "corpus-sha";

    public VectorSearchFakes()
    {
        Corpus = new Corpus(CorpusSha256, "fixture/source", "20240101", "1", [.. Enumerable.Range(1, 5).Select(Passage)]);
        CorpusReader = new FakeCorpusReader(Corpus);
        Records = new FakeVectorRecordsRepository(IndexBuilds);
    }

    public VectorSearchOptions Options { get; } = new() { SeedBatchSize = 2 };

    public Corpus Corpus { get; }

    public FakeVectorSearchDatabase Database { get; } = new();

    public FakeVectorIndexBuildsRepository IndexBuilds { get; } = new();

    public FakeVectorRecordsRepository Records { get; }

    public FakeCorpusReader CorpusReader { get; }

    public FakeVectorSearchOllamaClient Ollama { get; } = new();

    public IndexRunner IndexRunner => new(IndexBuilds, Records);

    public SeedRunner SeedRunner => new(Database, Records, CorpusReader, Ollama, IndexRunner, OptionsFor());

    public VectorSearchRunner SearchRunner => new(Database, Records, IndexRunner, Ollama, OptionsFor());

    public StatusRunner StatusRunner => new(
        Database, Records, CorpusReader, IndexRunner, new SeedJob(null!, NullLogger<SeedJob>.Instance),
        OptionsFor(), NullLogger<StatusRunner>.Instance);

    /// <summary>Stores the whole corpus, with both indexes built for it.</summary>
    public VectorSearchFakes Loaded()
    {
        Records.Store(Corpus, Corpus.Passages.Count, FakeVectorSearchOllamaClient.Digest);
        foreach (var method in VectorSearchMethods.Indexed) IndexBuilds.Add(VectorIndex.For(method, Corpus.Passages.Count));
        return this;
    }

    private Microsoft.Extensions.Options.IOptions<VectorSearchOptions> OptionsFor() => Microsoft.Extensions.Options.Options.Create(Options);

    private static CorpusPassage Passage(int number) => new(
        new RecordSource($"en:{number}", $"{number}", "Fixture", "https://example.org", "en", "fixture", "fixture", "1"), $"Passage {number}");
}
