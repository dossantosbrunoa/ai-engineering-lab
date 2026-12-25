using AiEngineeringLab.Application.UseCases.VectorSearch;
using AiEngineeringLab.Domain.VectorSearch;
using AiEngineeringLab.Infrastructure.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

/// <summary>
/// LAB-004's operations with every external resource replaced by a double, for tests with no database, Ollama or files.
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

    public VectorSearchSettings Settings { get; } = new() { SeedBatchSize = 2 };

    public Corpus Corpus { get; }

    public FakeVectorSearchDatabase Database { get; } = new();

    public FakeVectorIndexBuildsRepository IndexBuilds { get; } = new();

    public FakeVectorRecordsRepository Records { get; }

    public FakeCorpusReader CorpusReader { get; }

    public FakeVectorSearchOllamaClient Ollama { get; } = new();

    public VectorIndexService Indexes => new(IndexBuilds, Records);

    public SeedUseCase SeedUseCase => new(Database, Records, CorpusReader, Ollama, Indexes, SettingsOf());

    public VectorSearchUseCase SearchUseCase => new(Database, Records, Indexes, Ollama, SettingsOf());

    public StatusUseCase StatusUseCase => new(
        Database, Records, CorpusReader, Indexes, new SeedJob(null!, null!, NullLogger<SeedJob>.Instance),
        SettingsOf(), NullLogger<StatusUseCase>.Instance);

    /// <summary>Stores the whole corpus, with both indexes built for it.</summary>
    public VectorSearchFakes Loaded()
    {
        Records.Store(Corpus, Corpus.Passages.Count, FakeVectorSearchOllamaClient.Digest);
        foreach (var method in VectorSearchMethods.Indexed) IndexBuilds.Add(VectorIndex.For(method, Corpus.Passages.Count));
        return this;
    }

    private Microsoft.Extensions.Options.IOptions<VectorSearchSettings> SettingsOf() => Microsoft.Extensions.Options.Options.Create(Settings);

    private static CorpusPassage Passage(int number) => new(
        new RecordSource($"en:{number}", $"{number}", "Fixture", "https://example.org", "en", "fixture", "fixture", "1"), $"Passage {number}");
}
