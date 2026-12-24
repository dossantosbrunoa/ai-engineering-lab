using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AiEngineeringLab.Api.Features.VectorSearch.Application;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Endpoints;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Entities;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Files;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Files.Results;

namespace AiEngineeringLab.Tests.Features.VectorSearch;

public sealed class VectorSearchValidatorTests
{
    private static string[] Codes(IReadOnlyList<AiEngineeringLab.Api.Http.LabError> errors) => [.. errors.Select(error => error.Code)];

    private static SearchRequest Search(string? text = "solar energy", int? k = 5, string[]? methods = null, int? efSearch = null, int? probes = null) =>
        new(text, k, methods ?? ["exact"], efSearch, probes);

    [Fact]
    public void Search_KeepsTheTextAndChecksBlankLengthAndSurrogates()
    {
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(" text with spaces ")));
        Assert.Equal(["TEXT_REQUIRED"], Codes(VectorSearchValidator.ValidateSearch(Search(" \n"))));
        Assert.Equal(["TEXT_REQUIRED"], Codes(VectorSearchValidator.ValidateSearch(Search(null))));
        var tooLong = Assert.Single(VectorSearchValidator.ValidateSearch(Search(new string('x', 601))));
        Assert.Equal(("TEXT_TOO_LONG", "text"), (tooLong.Code, tooLong.Field));
        Assert.Equal(600, tooLong.Parameters!["maxLength"]);
        Assert.Equal(601, tooLong.Parameters!["actual"]);
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(new string('x', 600))));
        Assert.Equal(["INVALID_TEXT"], Codes(VectorSearchValidator.ValidateSearch(Search("a\uD800b"))));
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search("emoji 😀")));
        // A text error and a settings error are reported together.
        Assert.Equal(["TEXT_REQUIRED", "K_OUT_OF_RANGE"], Codes(VectorSearchValidator.ValidateSearch(Search("", k: 7))));
    }

    [Fact]
    public void Search_RequiresSearchEffortOfAtLeastK()
    {
        // Nothing is filtered out of the results (the search text is not stored), so K candidates are enough.
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(k: 20, methods: ["hnsw"], efSearch: 20)));
        var error = Assert.Single(VectorSearchValidator.ValidateSearch(Search(k: 20, methods: ["hnsw"], efSearch: 19)));
        Assert.Equal("SEARCH_EFFORT_OUT_OF_RANGE", error.Code);
        Assert.Equal(20, error.Parameters!["min"]);
        Assert.Equal(["SEARCH_EFFORT_OUT_OF_RANGE"], Codes(VectorSearchValidator.ValidateSearch(Search(methods: ["hnsw"], efSearch: 201))));
        // The search effort is not checked when HNSW is not requested.
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(k: 20, methods: ["exact"], efSearch: 1)));
    }

    [Fact]
    public void Search_DefaultSearchEffortIsRaisedToK()
    {
        Assert.Equal(40, VectorSearchValidator.EffectiveEfSearch(Search(k: 20, methods: ["hnsw"])));
        Assert.Equal(33, VectorSearchValidator.EffectiveEfSearch(Search(k: 20, methods: ["hnsw"], efSearch: 33)));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(50)]
    public void Search_RejectsKOutsideTheOfferedValues(int k)
    {
        Assert.Equal(["K_OUT_OF_RANGE"], Codes(VectorSearchValidator.ValidateSearch(Search(k: k))));
    }

    [Fact]
    public void Search_RejectsUnknownEmptyOrRepeatedMethods()
    {
        Assert.Equal(["INVALID_METHOD"], Codes(VectorSearchValidator.ValidateSearch(Search(methods: ["diskann"]))));
        Assert.Equal(["INVALID_METHOD"], Codes(VectorSearchValidator.ValidateSearch(Search(methods: []))));
        Assert.Equal(["INVALID_METHOD"], Codes(VectorSearchValidator.ValidateSearch(Search(methods: ["exact", "exact"]))));
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(methods: ["exact", "hnsw", "ivfflat"], probes: 3)));
        Assert.Equal(["PROBES_OUT_OF_RANGE"], Codes(VectorSearchValidator.ValidateSearch(Search(methods: ["ivfflat"], probes: 0))));
        // A first bound only; the search checks the lists of the actual index later (PostgreSQL tests).
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(methods: ["ivfflat"], probes: VectorSearchValidator.MaxIvfflatLists)));
        var tooMany = VectorSearchValidator.ValidateSearch(Search(methods: ["ivfflat"], probes: VectorSearchValidator.MaxIvfflatLists + 1));
        Assert.Equal(["PROBES_OUT_OF_RANGE"], Codes(tooMany));
        Assert.Equal(VectorSearchValidator.MaxIvfflatLists, tooMany[0].Parameters!["max"]);
    }
}

public sealed class VectorSearchRulesTests
{
    [Fact]
    public void Collection_AcceptsTheSameModelVersion_OrAnyWhenEmpty()
    {
        Assert.True(new StoredCollection(0, 0, [], null).AcceptsModel("abc"));
        Assert.True(new StoredCollection(1, 1, ["a"], "abc").AcceptsModel("abc"));
        Assert.False(new StoredCollection(1, 1, ["a"], "abc").AcceptsModel("abd"));
    }

    [Fact]
    public void Collection_ComesFromAnotherCorpus_WhenAnyPassageDoes()
    {
        Assert.False(new StoredCollection(0, 0, [], null).ComesFromAnotherCorpus("a"));
        Assert.False(new StoredCollection(2, 2, ["a"], "m").ComesFromAnotherCorpus("a"));
        Assert.True(new StoredCollection(2, 2, ["a", "b"], "m").ComesFromAnotherCorpus("a"));
    }

    [Fact]
    public void Corpus_MissingFrom_KeepsTheCorpusOrder()
    {
        static CorpusPassage Passage(string id) => new(new RecordSource(id, "1", "Fixture", "https://example.org", "en", "fixture", "1", "1"), "text");
        var corpus = new Corpus("sha", "fixture", "1", "1", [Passage("c"), Passage("a"), Passage("b")]);

        Assert.Equal(["c", "b"], corpus.MissingFrom(new HashSet<string> { "a" }).Select(passage => passage.SourceId));
    }

    [Fact]
    public void Neighbor_ShowsOnlyTheStartOfItsText()
    {
        static Neighbor Found(string content) => new(1, "seed", content, null, 0.1);
        Assert.Equal("short", Found("short").TextStart);
        Assert.Equal(Neighbor.TextStartLength, Found(new string('a', Neighbor.TextStartLength + 1)).TextStart.Length);
    }
}

public sealed class VectorIndexSettingsTests
{
    [Theory]
    [InlineData(100, 4)]
    [InlineData(573, 4)]
    [InlineData(10000, 10)]
    public void IvfflatLists_FollowRowsPerThousand_WithFourForSmallCollections(int records, int lists)
    {
        // rows / 1000 is pgvector's and Microsoft Learn's starting point; the 573 passages of the shared corpus would
        // get no list, and 1 list checks every vector, so the lab uses at least 4.
        Assert.Equal(lists, VectorIndex.IvfflatListsFor(records));
    }

    [Fact]
    public void AnIndex_IsCurrentOnlyForTheRecordsItWasBuiltFrom_WithTheirSettings()
    {
        static bool IvfflatIsCurrent(int lists, int builtFrom, int records) =>
            new VectorIndex(VectorSearchMethods.IvfFlat, builtFrom, lists, null, null).IsCurrent(records);
        static bool HnswIsCurrent(int m, int builtFrom, int records) =>
            new VectorIndex(VectorSearchMethods.Hnsw, builtFrom, null, m, 64).IsCurrent(records);

        Assert.True(IvfflatIsCurrent(4, 100, 100));
        Assert.True(HnswIsCurrent(16, 100, 100));
        // After the collection grows to 10,000, both are rebuilt; IVFFlat then needs 10 lists.
        Assert.False(IvfflatIsCurrent(4, 100, 10000));
        Assert.False(HnswIsCurrent(16, 100, 10000));
        Assert.False(IvfflatIsCurrent(4, 10000, 10000));
        Assert.True(IvfflatIsCurrent(10, 10000, 10000));
        Assert.False(HnswIsCurrent(8, 100, 100));
    }
}

public sealed class SearchRunTests
{
    /// <summary>A search that found these records, in this order.</summary>
    internal static SearchRun Run(string method, params long[] ids) =>
        new(method, SearchRun.OtherPlan, [.. ids.Select((id, index) => new Neighbor(id, "seed", "text", null, index * 0.1))], []);

    private static SearchRun ExactWithDistances(params double[] distances) =>
        new("exact", SearchRun.SequentialScan, [.. distances.Select((distance, index) => new Neighbor(index, "seed", "text", null, distance))], []);

    [Fact]
    public void Recall_IsTheSharedFractionOfTheExactNeighbors()
    {
        Assert.Equal(1.0, Run("hnsw", 5, 4, 3, 2, 1).Recall(Run("exact", 1, 2, 3, 4, 5), 5, 99));
        Assert.Equal(0.6, Run("hnsw", 1, 2, 3, 8, 9).Recall(Run("exact", 1, 2, 3, 4, 5), 5, 99), 12);
        // A method that returned fewer rows than K still counts the missing ones as misses.
        Assert.Equal(0.4, Run("hnsw", 1, 2).Recall(Run("exact", 1, 2, 3, 4, 5), 5, 99), 12);
        // The denominator is limited by the number of other records.
        Assert.Equal(1.0, Run("hnsw", 2, 1).Recall(Run("exact", 1, 2), 5, 2));
        Assert.Throws<ArgumentException>(() => Run("hnsw").Recall(Run("exact"), 5, 0));
        // The exact search reads K + 1 neighbors; the extra one never counts.
        Assert.Equal(0.5, Run("hnsw", 1, 3).Recall(Run("exact", 1, 2, 3), 2, 99), 12);
    }

    [Fact]
    public void Missed_ListsExactNeighborsNotFoundInExactOrder()
    {
        Assert.Equal([2L, 4L], Run("hnsw", 3, 1, 9).Missed(Run("exact", 1, 2, 3, 4, 5), 4));
    }

    [Fact]
    public void BoundaryTie_ComparesTheKthAndTheNextExactDistance()
    {
        Assert.True(ExactWithDistances(0.1, 0.2, 0.3, 0.3).HasBoundaryTie(3));
        Assert.False(ExactWithDistances(0.1, 0.2, 0.3, 0.31).HasBoundaryTie(3));
        Assert.False(ExactWithDistances(0.1, 0.2, 0.3).HasBoundaryTie(3));
    }

    [Fact]
    public void Median_OfOddAndEvenCounts()
    {
        Assert.Equal(3.0, (Run("exact") with { TimedRunsMilliseconds = [5, 1, 3, 9, 2] }).Median());
        Assert.Equal(2.5, (Run("exact") with { TimedRunsMilliseconds = [4, 1, 3, 2] }).Median());
        Assert.Throws<InvalidOperationException>(() => Run("exact").Median());
    }

    private static string Plan(string nodeType, string? indexName, string relation = "vector_records") =>
        JsonSerializer.Serialize(new[]
        {
            new
            {
                Plan = new Dictionary<string, object>
                {
                    ["Node Type"] = "Limit",
                    ["Plans"] = new[]
                    {
                        indexName is null
                            ? new Dictionary<string, object> { ["Node Type"] = nodeType, ["Relation Name"] = relation }
                            : new Dictionary<string, object> { ["Node Type"] = nodeType, ["Relation Name"] = relation, ["Index Name"] = indexName },
                    },
                },
            },
        });

    [Fact]
    public void PlanReader_NamesTheIndexOrTheSequentialScan()
    {
        Assert.Equal("hnswIndex", SearchPlanReader.MethodUsed(Plan("Index Scan", VectorSearchDbContext.HnswIndex)));
        Assert.Equal("ivfflatIndex", SearchPlanReader.MethodUsed(Plan("Index Scan", VectorSearchDbContext.IvfflatIndex)));
        Assert.Equal("sequentialScan", SearchPlanReader.MethodUsed(Plan("Seq Scan", null)));
        // Another index (for example the unique source ID index) is not a vector search.
        Assert.Equal("other", SearchPlanReader.MethodUsed(Plan("Index Scan", "ux_vector_records_source_id")));
    }

    [Fact]
    public void PlanMatches_OnlyWhenThePlanUsedTheRequestedMethod()
    {
        static bool Matches(string method, string methodUsed) => (Run(method) with { MethodUsed = methodUsed }).PlanMatches;
        Assert.True(Matches("exact", "sequentialScan"));
        Assert.True(Matches("hnsw", "hnswIndex"));
        Assert.True(Matches("ivfflat", "ivfflatIndex"));
        // A wrong index, or no index, does not match the requested method.
        Assert.False(Matches("hnsw", "ivfflatIndex"));
        Assert.False(Matches("ivfflat", "sequentialScan"));
        Assert.False(Matches("exact", "other"));
    }

    [Fact]
    public void Sql_UsesFixedIdentifiersCosineDistanceAndParameters()
    {
        Assert.Equal(
            "CREATE INDEX vector_records_embedding_hnsw_idx ON vector_records USING hnsw (embedding_hnsw vector_cosine_ops) WITH (m = 16, ef_construction = 64)",
            VectorIndexBuildsRepository.CreateIndexSql("hnsw", 100));
        Assert.Equal(
            "CREATE INDEX vector_records_embedding_ivfflat_idx ON vector_records USING ivfflat (embedding_ivfflat vector_cosine_ops) WITH (lists = 4)",
            VectorIndexBuildsRepository.CreateIndexSql("ivfflat", 100));
        Assert.Equal(
            "CREATE INDEX vector_records_embedding_ivfflat_idx ON vector_records USING ivfflat (embedding_ivfflat vector_cosine_ops) WITH (lists = 10)",
            VectorIndexBuildsRepository.CreateIndexSql("ivfflat", 10000));

        var hnsw = VectorRecordsRepository.SearchSql("hnsw");
        Assert.Contains("ORDER BY embedding_hnsw <=> @query\n", hnsw);
        Assert.Contains("LIMIT @limit", hnsw);
        // The search text is not stored, so nothing is filtered out after the index scan.
        Assert.DoesNotContain("WHERE", hnsw);
        Assert.Contains("ORDER BY embedding_ivfflat <=> @query\n", VectorRecordsRepository.SearchSql("ivfflat"));
        // Only exact search breaks ties by ID: a second sort key would stop an index from being used.
        Assert.Contains("ORDER BY embedding_hnsw <=> @query, id", VectorRecordsRepository.SearchSql("exact"));
    }

    [Fact]
    public void PlannerSettings_ArePerMethod()
    {
        Assert.Equal([("enable_indexscan", "off")], VectorRecordsRepository.PlannerSettings("exact", 40, 1));
        Assert.Equal([("enable_seqscan", "off"), ("hnsw.ef_search", "41")], VectorRecordsRepository.PlannerSettings("hnsw", 41, 1));
        Assert.Equal([("enable_seqscan", "off"), ("ivfflat.probes", "3")], VectorRecordsRepository.PlannerSettings("ivfflat", 40, 3));
    }
}

/// <summary>Corpus files written by the tests. The texts are project-written fixtures, not Wikipedia text.</summary>
public static class CorpusFixture
{
    public static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    public static string Line(string id, string language, string text, string? textSha = null) => JsonSerializer.Serialize(new Dictionary<string, string>
    {
        ["id"] = id,
        ["language"] = language,
        ["title"] = $"Fixture {id}",
        ["source_url"] = $"https://example.org/{id}",
        ["article_id"] = id.Split(':')[1],
        ["text"] = text,
        ["text_sha256"] = textSha ?? Sha(text),
    });

    /// <summary>Lines "en:1:a", "pt:2:b", ... with short project-written texts.</summary>
    public static string[] Lines(int count) =>
        [.. Enumerable.Range(1, count).Select(i => Line($"{(i % 2 == 1 ? "en" : "pt")}:{i}:fixture{i}", i % 2 == 1 ? "en" : "pt", $"Fixture passage number {i} written for tests."))];

    /// <summary>Writes corpus.jsonl and a matching manifest.json to a new temporary folder and returns its path.</summary>
    public static string Write(IReadOnlyList<string> lines, int? manifestCount = null, string? manifestSha = null)
    {
        var directory = Directory.CreateTempSubdirectory("lab004-corpus-").FullName;
        var corpus = string.Join('\n', lines) + "\n";
        File.WriteAllText(Path.Combine(directory, "corpus.jsonl"), corpus, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(directory, "manifest.json"), JsonSerializer.Serialize(new
        {
            sha256 = manifestSha ?? Sha(corpus),
            source = "fixture/source",
            snapshot = "20240101",
            revision = "0123456789abcdef0123456789abcdef01234567",
            count = manifestCount ?? lines.Count,
        }));
        return directory;
    }
}

public sealed class CorpusReaderTests
{
    private static Task<CorpusLoadResult> Load(string directory)
    {
        var reader = new CorpusReader(
            Microsoft.Extensions.Options.Options.Create(new VectorSearchOptions { CorpusDirectory = directory }),
            new TestEnvironment());
        return reader.LoadAsync(CancellationToken.None);
    }

    private sealed class TestEnvironment : Microsoft.Extensions.Hosting.IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Test";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    [Fact]
    public async Task Load_KeepsRecordsInOrderWithTheirAttribution()
    {
        var result = await Load(CorpusFixture.Write(CorpusFixture.Lines(4)));

        Assert.Null(result.ErrorCode);
        var corpus = result.Corpus!;
        Assert.Equal(["en:1:fixture1", "pt:2:fixture2", "en:3:fixture3", "pt:4:fixture4"], corpus.Passages.Select(passage => passage.SourceId));
        Assert.Equal(
            new RecordSource(
                "en:1:fixture1", "1", "Fixture en:1:fixture1", "https://example.org/en:1:fixture1", "en",
                "fixture/source", "20240101", "0123456789abcdef0123456789abcdef01234567"),
            corpus.Passages[0].Source);
        Assert.Equal(("fixture/source", "20240101", "0123456789abcdef0123456789abcdef01234567"), (corpus.Source, corpus.Snapshot, corpus.Revision));
    }

    [Fact]
    public async Task Load_MissingFolderIsCorpusMissing()
    {
        var result = await Load(Path.Combine(Path.GetTempPath(), "lab004-does-not-exist-" + Guid.NewGuid()));
        Assert.Equal(("CORPUS_MISSING", (string?)null), (result.ErrorCode, result.Reason));
    }

    [Fact]
    public async Task Load_RejectsAChangedFile()
    {
        var result = await Load(CorpusFixture.Write(CorpusFixture.Lines(2), manifestSha: new string('0', 64)));
        Assert.Equal(("CORPUS_INVALID", "checksum"), (result.ErrorCode, result.Reason));
    }

    [Fact]
    public async Task Load_RejectsWrongCountDuplicateLanguageAndTextHash()
    {
        Assert.Equal("count", (await Load(CorpusFixture.Write(CorpusFixture.Lines(2), manifestCount: 3))).Reason);

        var line = CorpusFixture.Line("en:1:a", "en", "Same text.");
        Assert.Equal("duplicate", (await Load(CorpusFixture.Write([line, line]))).Reason);
        Assert.Equal("language", (await Load(CorpusFixture.Write([CorpusFixture.Line("es:1:a", "es", "Texto.")]))).Reason);
        Assert.Equal("checksum", (await Load(CorpusFixture.Write([CorpusFixture.Line("en:1:a", "en", "Text.", new string('a', 64))]))).Reason);
        Assert.Equal("line", (await Load(CorpusFixture.Write(["{\"id\":\"en:1:a\"}"]))).Reason);
        Assert.Equal("line", (await Load(CorpusFixture.Write(["not json"]))).Reason);
    }

    [Fact]
    public void DefaultDirectory_IsTheDatasetFolderOfTheRepository()
    {
        // On the host, the content root is the API project folder (src/backend/AiEngineeringLab.Api).
        var repository = new DirectoryInfo(AppContext.BaseDirectory);
        while (repository is not null && !File.Exists(Path.Combine(repository.FullName, "compose.yaml"))) repository = repository.Parent;
        Assert.NotNull(repository);
        var reader = new CorpusReader(
            Microsoft.Extensions.Options.Options.Create(new VectorSearchOptions()),
            new TestEnvironment { ContentRootPath = Path.Combine(repository.FullName, "src", "backend", "AiEngineeringLab.Api") });

        // The corpus shared with LAB-005 (ADR-014): both labs read the same folder.
        var expected = Path.Combine(repository.FullName, "datasets", "wikipedia");
        Assert.Equal(Path.TrimEndingDirectorySeparator(expected), Path.TrimEndingDirectorySeparator(reader.Directory));
        Assert.True(File.Exists(Path.Combine(reader.Directory, "prepare_corpus.mjs")));
        Assert.Equal(
            new VectorSearchOptions().CorpusDirectory,
            new AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.HybridSearchOptions().CorpusDirectory);
    }

    [Fact]
    public void ALineOfTheSharedCorpus_IsRead_WithTheFieldsThisLabDoesNotUseIgnored()
    {
        // A line in the format of datasets/wikipedia/prepare_corpus.mjs, with a project-written text.
        const string text = "A project-written passage in the format of the shared corpus.";
        var line = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["id"] = "en:3383:0:0123456789abcdef",
            ["language"] = "en",
            ["title"] = "Brazil",
            ["source_url"] = "https://en.wikipedia.org/w/index.php?oldid=1265969125",
            ["article_id"] = "3383",
            ["revision_id"] = "1265969125",
            ["paragraph_index"] = 0,
            ["theme"] = "geography",
            ["text"] = text,
            ["text_sha256"] = CorpusFixture.Sha(text),
        });

        var (passages, reason) = CorpusReader.Parse(line + "\n", 1, "source", "snapshot", "revision");

        Assert.Null(reason);
        var passage = Assert.Single(passages!);
        Assert.Equal(("en:3383:0:0123456789abcdef", "Brazil", "3383", text), (passage.SourceId, passage.Source.Title, passage.Source.ArticleId, passage.Content));
    }
}

public sealed class SeedJobTests
{
    private sealed class CountingLease : IDisposable
    {
        public int Disposed { get; private set; }

        public void Dispose() => Disposed++;
    }

    [Fact]
    public void Start_ReleasesTheLeaseWhenTheLoadingCannotBeQueued()
    {
        // The service is not running, so the first loading stays in the queue of one and the second cannot enter it.
        var job = new SeedJob(null!, Microsoft.Extensions.Logging.Abstractions.NullLogger<SeedJob>.Instance);
        var plan = new SeedPlan(100, new Corpus(new string('0', 64), "fixture/source", "20240101", new string('0', 40), []), [], 0);
        var first = new CountingLease();
        var second = new CountingLease();

        job.Start(plan, first);
        Assert.Throws<InvalidOperationException>(() => job.Start(plan, second));

        Assert.Equal((0, 1), (first.Disposed, second.Disposed));
    }
}
