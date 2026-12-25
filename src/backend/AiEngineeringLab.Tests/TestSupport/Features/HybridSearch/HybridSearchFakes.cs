using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Application.UseCases.HybridSearch;
using AiEngineeringLab.Domain.Embeddings;
using AiEngineeringLab.Domain.HybridSearch;
using AiEngineeringLab.Infrastructure.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using static AiEngineeringLab.Tests.TestSupport.Features.HybridSearch.HybridCorpusFixture;

namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>
/// LAB-005's operations with every external resource replaced by a double, for tests with no database, Ollama or files.
/// The corpus has five passages and the loading takes two at a time. One example search is judged for it.
/// </summary>
public sealed class HybridSearchFakes
{
    public const string CorpusSha256 = "corpus-sha";

    public HybridSearchFakes()
    {
        Database = new FakeHybridSearchDatabase { Journal = Journal };
        Collection = new FakeCollectionRepository { Journal = Journal };
        Passages = new FakePassagesRepository { Journal = Journal };
        Ollama = new FakeHybridSearchOllamaClient { Journal = Journal };
        CorpusReader = new FakeCorpusReader(Corpus);
        ExampleSearches = new FakeExampleSearchesReader(new ExampleLoadResult(Examples, null));
    }

    /// <summary>The calls to the database, the repositories and the model, in order.</summary>
    public CallJournal Journal { get; } = new();

    public HybridRetrievalSettings Settings { get; } = new() { SeedBatchSize = 2 };

    public Corpus Corpus { get; } = new(CorpusSha256, "fixture", "fixture", "1",
    [
        Passage("a", "red planet"), Passage("b", "blue planet"), Passage("c", "red star"), Passage("d", "green leaf"), Passage("e", "old bridge"),
    ]);

    public ExampleSearchSet Examples { get; } = new(CorpusSha256, [new ExampleSearch("example-1", "red planet", "en", "exact", [new JudgedPassage("a", 2)])]);

    public FakeHybridSearchDatabase Database { get; }

    public FakeCollectionRepository Collection { get; }

    public FakePassagesRepository Passages { get; }

    public FakeCorpusReader CorpusReader { get; }

    public FakeExampleSearchesReader ExampleSearches { get; }

    public FakeHybridSearchOllamaClient Ollama { get; }

    public CollectionService CollectionService => new(Collection, Passages, CorpusReader);

    public SeedService SeedService => new(Database, CollectionService, Collection, Passages, CorpusReader, Ollama, SettingsOf());

    public HybridRetrievalService RetrievalService => new(Database, Passages, CollectionService, Ollama, SettingsOf());

    public UsableExamplesService UsableExamplesService => new(Passages);

    public HybridSearchUseCase SearchUseCase => new(RetrievalService, UsableExamplesService, ExampleSearches);

    public StatusUseCase StatusUseCase => new(
        Database, CollectionService, CorpusReader, ExampleSearches, UsableExamplesService, new SeedJob(null!, null!, NullLogger<SeedJob>.Instance), SettingsOf(),
        NullLogger<StatusUseCase>.Instance);

    /// <summary>Records a loading of the corpus and stores its first <paramref name="count"/> passages.</summary>
    public HybridSearchFakes Loaded(int count = 5)
    {
        Collection.Recorded = new CollectionResult(
            CorpusSha256, Corpus.Passages.Count, Settings.Model, FakeHybridSearchOllamaClient.Digest, EmbeddingFormats.DocumentProfile);
        Passages.Store(Corpus.Passages.Take(count), CorpusSha256, FakeHybridSearchOllamaClient.Digest);
        return this;
    }

    private Microsoft.Extensions.Options.IOptions<HybridRetrievalSettings> SettingsOf() => Microsoft.Extensions.Options.Options.Create(Settings);
}
