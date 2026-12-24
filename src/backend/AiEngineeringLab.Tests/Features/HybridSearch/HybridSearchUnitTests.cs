using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AiEngineeringLab.Api.Features.HybridSearch.Application;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Api.Features.HybridSearch.Endpoints;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files;

namespace AiEngineeringLab.Tests.Features.HybridSearch;

/// <summary>
/// Tests of the lab's algorithms and file readers with hand-written fixtures. No Wikipedia text is used: the passages
/// below were written for these tests.
/// </summary>
public sealed class HybridSearchUnitTests
{
    private const double K1 = 1.2;
    private const double B = 0.75;

    // ---- Word extraction (LAB-002's policy) -----------------------------------------------------------------------

    [Theory]
    [InlineData("The cat sat.", new[] { "the", "cat", "sat" })]
    [InlineData("Água, ÁGUA e agua", new[] { "água", "água", "e", "agua" })]
    [InlineData("E104: tela-preta 3,5", new[] { "e104", "tela", "preta", "3", "5" })]
    [InlineData("!!!", new string[0])]
    public void ExtractWords_FollowsLab002(string text, string[] expected) =>
        Assert.Equal(expected, LexicalSearch.ExtractWords(text));

    [Fact]
    public void ExtractWords_TreatsBothWaysOfTypingAnAccentAsTheSameWord() =>
        Assert.Equal(LexicalSearch.ExtractWords("café"), LexicalSearch.ExtractWords("café"));

    // ---- BM25 against an independent calculation of the formula ------------------------------------------------------

    /// <summary>
    /// Four passages, N = 4, lengths 4, 5, 4 and 2 (average 3.75). "x" is in every passage (DF = N). The search text
    /// repeats "whale" (counted once), writes "shark" in another case and has "cafe" without its accent, which no
    /// passage contains ("café" is a different word).
    /// </summary>
    private static readonly CorpusPassage[] Fixture =
    [
        Passage("a", "x whale whale shark"),
        Passage("b", "x baleia é um mamífero"),
        Passage("c", "x Shark SHARK café"),
        Passage("d", "x nothing"),
    ];

    private static CorpusPassage Passage(string sourceId, string content) => new(
        new PassageSource(sourceId, "1", "Fixture", "https://example.org", "en", "astronomy", 0, "fixture", "fixture", "1"), content);

    private const string FixtureSearch = "Whale SHARK whale x café cafe";

    /// <summary>The formula written out with the fixture's numbers, independently of the lab's code.</summary>
    private static double Expected(int df, int tf, int length) =>
        Math.Log(1 + (4 - df + 0.5) / (df + 0.5)) * tf / (tf + 1.2 * (1 - 0.75 + 0.75 * length / 3.75));

    [Fact]
    public void Bm25_MatchesTheFormula_WithDfEqualToN_RepeatedWords_AccentsAndLetterCase()
    {
        var scoring = LexicalSearch.Score(FixtureSearch, Fixture, K1, B);

        Assert.Equal(["whale", "shark", "x", "café", "cafe"], scoring.SearchWords);
        Assert.Equal(["cafe"], scoring.NotInCollection);

        var expected = new Dictionary<string, double>
        {
            // whale (DF 1, TF 2) + shark (DF 2, TF 1) + x (DF 4, TF 1), length 4.
            ["a"] = Expected(1, 2, 4) + Expected(2, 1, 4) + Expected(4, 1, 4),
            ["b"] = Expected(4, 1, 5),
            // shark (TF 2, from "Shark" and "SHARK") + x + café (DF 1), length 4.
            ["c"] = Expected(2, 2, 4) + Expected(4, 1, 4) + Expected(1, 1, 4),
            ["d"] = Expected(4, 1, 2),
        };
        Assert.Equal(4, scoring.Ranked.Count);
        foreach (var item in scoring.Ranked)
        {
            Assert.Equal(expected[item.Passage.SourceId], item.Score, 1e-9);
        }

        Assert.Equal(expected.OrderByDescending(pair => pair.Value).Select(pair => pair.Key), scoring.Ranked.Select(item => item.Passage.SourceId));
        Assert.Equal(["whale", "shark", "x"], scoring.Ranked.Single(item => item.Passage.SourceId == "a").MatchedWords);
        // A word that every passage contains still has an IDF above 0.
        Assert.True(LexicalSearch.Idf(4, 4) > 0);
    }

    [Fact]
    public void Bm25_LeavesOutPassagesWithoutSearchWords_AndOrdersTiesBySourceId()
    {
        CorpusPassage[] passages = [Passage("p2", "tie tie"), Passage("p1", "tie tie"), Passage("p3", "nothing in common")];

        var scoring = LexicalSearch.Score("tie", passages, K1, B);

        Assert.Equal(["p1", "p2"], scoring.Ranked.Select(item => item.Passage.SourceId));
        Assert.Equal(scoring.Ranked[0].Score, scoring.Ranked[1].Score);
    }

    [Fact]
    public void Bm25_SearchWords_KeepTheOrderOfTheirFirstOccurrence() =>
        Assert.Equal(["moon", "comet", "sun"], LexicalSearch.Score("Moon comet MOON sun comet", [Passage("a", "moon")], 1.2, 0.75).SearchWords);

    [Fact]
    public void TextStart_NeverEndsInTheMiddleOfASurrogatePair()
    {
        // 299 letters, then an emoji (two UTF-16 units) across the 300-unit limit.
        var content = new string('a', 299) + "😀" + "tail";

        var start = Passage("a", content).TextStart;

        Assert.Equal(new string('a', 299), start);
        Assert.False(SearchTextRules.HasLoneSurrogate(start));
        Assert.Equal(300, Passage("a", new string('a', 300) + "😀").TextStart.Length);
    }

    [Fact]
    public void Bm25_ASearchWithoutWords_GivesAnEmptyList() =>
        Assert.Empty(LexicalSearch.Score("!!! ???", Fixture, K1, B).Ranked);

    [Theory]
    [InlineData(1, 0.45)]
    [InlineData(3, 0.71)]
    [InlineData(10, 0.89)]
    public void Bm25_Saturation_InAPassageOfAverageLength(int termFrequency, double factorOfIdf) =>
        Assert.Equal(factorOfIdf, Math.Round(LexicalSearch.WordScore(1, termFrequency, 10, 10, K1, B), 2), 1e-12);

    // ---- Reciprocal Rank Fusion -------------------------------------------------------------------------------------

    [Fact]
    public void Rrf_KeepsPassagesFoundByOneMethodOnly_AndAddsBothContributions()
    {
        var fused = ReciprocalRankFusion.Fuse(["A", "B", "C"], ["C", "A", "D"]);

        Assert.Equal(["A", "C", "B", "D"], fused.Select(item => item.SourceId));
        Assert.Equal(1.0 / 61 + 1.0 / 62, fused[0].Score, 1e-12);
        Assert.Equal((1, 2), (fused[0].LexicalRank, fused[0].VectorRank));
        Assert.Equal((2, (int?)null), (fused[2].LexicalRank, fused[2].VectorRank));
        Assert.Equal(((int?)null, 3), (fused[3].LexicalRank, fused[3].VectorRank));
    }

    [Fact]
    public void Rrf_UsesOnlyTheFirst20OfEachList_AndAcceptsAShorterLexicalList()
    {
        var vector = Enumerable.Range(1, 25).Select(i => $"v{i:00}").ToList();

        var fused = ReciprocalRankFusion.Fuse(["v21"], vector);

        Assert.Equal(21, fused.Count);
        var late = fused.Single(item => item.SourceId == "v21");
        Assert.Equal((1, (int?)null), (late.LexicalRank, late.VectorRank));
        Assert.DoesNotContain(fused, item => item.SourceId == "v22");
    }

    [Fact]
    public void Rrf_BreaksTiesByBestPosition_ThenBySourceId()
    {
        // Equal scores come from symmetric lists: P and Q are 1st and 2nd in opposite lists (same sum, same best
        // position), and X and Y are each 1st in one list only.
        Assert.Equal(["P", "Q"], ReciprocalRankFusion.Fuse(["Q", "P"], ["P", "Q"]).Select(item => item.SourceId));
        Assert.Equal(["X", "Y"], ReciprocalRankFusion.Fuse(["Y"], ["X"]).Select(item => item.SourceId));

        // With constant 0 the three scores are exactly 1 (1/1, 1/1 and 1/2 + 1/2). A's best position is 2, so it comes
        // last although "A" is first by source ID; B and C share best position 1 and are ordered by source ID.
        Assert.Equal(["B", "C", "A"], ReciprocalRankFusion.Fuse(["B", "A"], ["C", "A"], constant: 0).Select(item => item.SourceId));
    }

    // ---- Measures ---------------------------------------------------------------------------------------------------

    [Fact]
    public void Measures_CountMissingResultsAsNotRelevant()
    {
        var relevant = new HashSet<string> { "b", "z" };
        string[] results = ["a", "b", "c"];

        Assert.Equal(1.0 / 5, SearchMeasures.PrecisionAt(5, results, relevant), 1e-12);
        Assert.Equal(0.5, SearchMeasures.RecallAt(5, results, relevant));
        Assert.Equal(0.5, SearchMeasures.ReciprocalRankAt(5, results, relevant));
        Assert.Equal(0, SearchMeasures.ReciprocalRankAt(5, ["a", "c"], relevant));
    }

    [Fact]
    public void Measures_WithNoRelevantPassage_DoNotApply()
    {
        var none = new HashSet<string>();

        Assert.Equal(0, SearchMeasures.PrecisionAt(5, ["a"], none));
        Assert.Null(SearchMeasures.RecallAt(5, ["a"], none));
        Assert.Null(SearchMeasures.ReciprocalRankAt(5, ["a"], none));
    }

    [Fact]
    public void Evaluate_CountsOnlyGrade2()
    {
        var example = new ExampleSearch("e", "text", "en", "exact", [new("b", 2), new("a", 1)]);

        var measures = example.Evaluate(5, ["a", "b"], ["a"], ["b", "a"]);

        Assert.Equal([1.0 / 5, 0, 1.0 / 5], measures.Select(measure => measure.Precision));
        Assert.Equal([0.5, 0, 1.0], measures.Select(measure => measure.ReciprocalRank!.Value));
        Assert.Equal(["lexical", "vector", "hybrid"], measures.Select(measure => measure.Method));
    }

    // ---- Example file -----------------------------------------------------------------------------------------------

    private static readonly string Sha = new('a', 64);

    private static byte[] ExampleBytes(object examples, string? sha = null) =>
        JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object> { ["corpus_sha256"] = sha ?? Sha, ["examples"] = examples });

    private static object Example(string id, string text, string category = "exact", object? judgments = null) => new Dictionary<string, object>
    {
        ["id"] = id, ["text"] = text, ["language"] = "en", ["category"] = category,
        ["judgments"] = judgments ?? new[] { new Dictionary<string, object> { ["source_id"] = "en:1:0:x", ["grade"] = 2 } },
    };

    [Fact]
    public void ExampleFile_Valid_IsRead()
    {
        var result = ExampleSearchesReader.Parse(ExampleBytes(new[] { Example("e1", "one"), Example("e2", "two", "no-relevant", Array.Empty<object>()) }));

        Assert.Null(result.Unavailable);
        Assert.Equal(["e1", "e2"], result.Set!.Examples.Select(example => example.Id));
        Assert.Empty(result.Set.Examples[1].Judgments);
    }

    public static TheoryData<byte[]> InvalidExampleFiles() =>
    [
        Encoding.UTF8.GetBytes("{ not json"),
        ExampleBytes(new[] { Example("e1", "one") }, sha: "short"),
        ExampleBytes(Array.Empty<object>()),
        ExampleBytes(new[] { Example("e1", "one"), Example("e1", "two") }),
        ExampleBytes(new[] { Example("e1", "same"), Example("e2", "same") }),
        ExampleBytes(new[] { Example("e1", "one", "unknown") }),
        ExampleBytes(new[] { Example("e1", "   ") }),
        ExampleBytes(new[] { Example("e1", new string('a', 601)) }),
        // A lone surrogate, written as a JSON escape (the serializer would not write one). The JSON reader already refuses
        // it, so this case is rejected by the parser; the blank and 601-character cases reach the text validator.
        Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(ExampleBytes(new[] { Example("e1", "LONE") })).Replace("LONE", "a\\ud800b", StringComparison.Ordinal)),
        ExampleBytes(new[] { Example("e1", "one", judgments: new[] { new Dictionary<string, object> { ["source_id"] = "s", ["grade"] = 3 } }) }),
        ExampleBytes(new[] { Example("e1", "one", judgments: new[]
        {
            new Dictionary<string, object> { ["source_id"] = "s", ["grade"] = 2 },
            new Dictionary<string, object> { ["source_id"] = "s", ["grade"] = 1 },
        }) }),
    ];

    [Theory]
    [MemberData(nameof(InvalidExampleFiles))]
    public void ExampleFile_Invalid_IsReported(byte[] bytes) =>
        Assert.Equal(ExampleSearchSet.Invalid, ExampleSearchesReader.Parse(bytes).Unavailable);

    /// <summary>A collection of 2 expected passages; each origin is a corpus and the model digest "m".</summary>
    private static StoredCollection Collection(string? corpus, int stored, params string[] passageCorpora) =>
        new(corpus, corpus is null ? null : 2, null, corpus is null ? null : "m", null, stored, [.. passageCorpora.Select(sha => (sha, "m"))]);

    [Fact]
    public void Collection_ComesFromAnotherCorpus_WhenAnyRecordOfItSaysSo()
    {
        Assert.False(Collection(null, 0).ComesFromAnotherCorpus("a"));
        Assert.False(Collection("a", 1, "a").ComesFromAnotherCorpus("a"));
        Assert.True(Collection("b", 0).ComesFromAnotherCorpus("a"));
        Assert.True(Collection("a", 2, "a", "b").ComesFromAnotherCorpus("a"));
        // Passages without the collection row come from a loading the lab did not record.
        Assert.True(Collection(null, 1, "a").ComesFromAnotherCorpus("a"));
    }

    [Fact]
    public void Collection_AcceptsTheSameModelVersion_OrAnyWhenNotStarted()
    {
        Assert.True(Collection(null, 0).AcceptsModel("abc"));
        Assert.True(Collection("a", 0).AcceptsModel("m"));
        Assert.False(Collection("a", 0).AcceptsModel("n"));
    }

    [Fact]
    public void Collection_IsComplete_OnlyWithEveryPassageFromOneCorpusAndModel()
    {
        Assert.True(Collection("a", 2, "a").Complete);
        Assert.False(Collection("a", 1, "a").Complete);
        Assert.False(Collection("a", 2, "a", "b").Complete);
        Assert.False((Collection("a", 2) with { PassageOrigins = [("a", "m"), ("a", "n")] }).Complete);
        Assert.False(Collection(null, 0).Complete);
    }

    [Fact]
    public void Collection_MustBeReset_WhenLoadingMoreCannotCompleteIt()
    {
        Assert.False(Collection(null, 0).MustBeReset);
        Assert.False(Collection("a", 1, "a").MustBeReset);
        Assert.True(Collection("a", 1, "b").MustBeReset);
        Assert.True(Collection(null, 1, "a").MustBeReset);
    }

    [Fact]
    public void Corpus_MissingFrom_KeepsTheCorpusOrder()
    {
        var corpus = new Corpus("sha", "fixture", "fixture", "1", Fixture);

        Assert.Equal(["a", "c", "d"], corpus.MissingFrom(new HashSet<string> { "b" }).Select(passage => passage.SourceId));
    }

    [Fact]
    public void ExampleFile_IsCheckedAgainstTheStoredCollection()
    {
        var set = ExampleSearchesReader.Parse(ExampleBytes(new[] { Example("e1", "one") })).Set!;

        Assert.Equal(ExampleSearchSet.CorpusMismatch, set.ProblemWith(new string('b', 64), new HashSet<string> { "en:1:0:x" }));
        Assert.Equal(ExampleSearchSet.UnknownPassage, set.ProblemWith(Sha, new HashSet<string>()));
        Assert.Null(set.ProblemWith(Sha.ToUpperInvariant(), new HashSet<string> { "en:1:0:x" }));
    }

    /// <summary>
    /// The API's settings point both labs to the shared corpus folder (ADR-014), the one that holds this lab's example
    /// searches. appsettings.json overrides the options' defaults at runtime, so it is checked on its own.
    /// </summary>
    [Fact]
    public void Appsettings_PointBothLabsToTheSharedCorpusFolder()
    {
        var path = RepositoryFile("src", "backend", "AiEngineeringLab.Api", "appsettings.json");
        using var settings = JsonDocument.Parse(File.ReadAllText(path));
        var hybrid = settings.RootElement.GetProperty("HybridSearch").GetProperty("CorpusDirectory").GetString();
        var vector = settings.RootElement.GetProperty("VectorSearch").GetProperty("CorpusDirectory").GetString();

        Assert.Equal(hybrid, vector);
        var folder = Path.GetFullPath(hybrid!, Path.GetDirectoryName(path)!);
        Assert.Equal("wikipedia", new DirectoryInfo(folder).Name);
        Assert.True(File.Exists(Path.Combine(folder, ExampleSearchesReader.FileName)));
    }

    /// <summary>The committed example file (no Wikipedia text) is valid and follows the specification's quotas per language.</summary>
    [Fact]
    public void CommittedExampleFile_FollowsTheQuotas()
    {
        var file = ExampleSearchesReader.Parse(File.ReadAllBytes(RepositoryFile("datasets", "wikipedia", ExampleSearchesReader.FileName))).Set;

        Assert.NotNull(file);
        foreach (var language in new[] { "en", "pt" })
        {
            var counts = file.Examples.Where(example => example.Language == language).GroupBy(example => example.Category).ToDictionary(g => g.Key, g => g.Count());
            Assert.Equal(new Dictionary<string, int>
            {
                ["exact"] = 3, ["other-words"] = 3, ["other-language"] = 2, ["name-and-other-words"] = 1, ["no-relevant"] = 1,
            }, counts);
        }

        Assert.All(file.Examples.Where(example => example.Category == "no-relevant"), example => Assert.DoesNotContain(example.Judgments, judgment => judgment.Grade == 2));
        Assert.All(file.Examples.Where(example => example.Category != "no-relevant"), example => Assert.Contains(example.Judgments, judgment => judgment.Grade == 2));
    }

    // ---- Corpus reader ----------------------------------------------------------------------------------------------

    [Fact]
    public void Corpus_ReadsTheNewFields()
    {
        var (passages, reason) = CorpusReader.Parse(string.Join('\n', HybridCorpusFixture.Lines(20)), 20, "dataset", "snapshot");

        Assert.Null(reason);
        Assert.Equal(20, passages!.Count);
        Assert.Equal(
            new PassageSource("en:1:0:f1", "1", "Fixture en:1:0:f1", "https://example.org/en:1:0:f1", "en", "astronomy", 1, "dataset", "snapshot", "701"),
            passages[0].Source);
        Assert.Equal(("Fixture passage number 1 written for tests.", 0L), (passages[0].Content, passages[0].Id));
    }

    [Theory]
    [InlineData("revision_id", null, "line")]
    [InlineData("theme", "cooking", "line")]
    [InlineData("paragraph_index", -1, "line")]
    [InlineData("language", "fr", "language")]
    public void Corpus_RejectsInvalidLines(string field, object? value, string reason)
    {
        var lines = HybridCorpusFixture.Lines(20);
        lines[3] = HybridCorpusFixture.Line("en:4:0:d", "en", "Fixture passage four.", change: (field, value));

        Assert.Equal(reason, CorpusReader.Parse(string.Join('\n', lines), 20, "dataset", "snapshot").Reason);
    }

    [Fact]
    public void Corpus_NeedsAtLeast20Passages() =>
        Assert.Equal(Corpus.InvalidCount, CorpusReader.Parse(string.Join('\n', HybridCorpusFixture.Lines(19)), 19, "dataset", "snapshot").Reason);

    // ---- Validation -------------------------------------------------------------------------------------------------

    [Fact]
    public void Validation_ChecksTextAndK()
    {
        Assert.Equal(["TEXT_REQUIRED", "K_OUT_OF_RANGE"], HybridSearchValidator.ValidateSearch(new SearchRequest("  ", 20)).Select(error => error.Code));
        Assert.Equal(["TEXT_TOO_LONG"], HybridSearchValidator.ValidateSearch(new SearchRequest(new string('a', 601), 5)).Select(error => error.Code));
        Assert.Equal(["INVALID_TEXT"], HybridSearchValidator.ValidateSearch(new SearchRequest("a\uD800", 10)).Select(error => error.Code));
        Assert.Empty(HybridSearchValidator.ValidateSearch(new SearchRequest("!!!", 10)));
    }

    public static string RepositoryFile(params string[] parts)
    {
        var relative = Path.Combine(parts);
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, relative))) directory = directory.Parent;
        Assert.NotNull(directory);
        return Path.Combine(directory.FullName, relative);
    }
}

/// <summary>A corpus written for the tests, with this lab's fields; no Wikipedia text.</summary>
public static class HybridCorpusFixture
{
    public static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    public static string Line(string id, string language, string text, (string Field, object? Value)? change = null)
    {
        var line = new Dictionary<string, object?>
        {
            ["id"] = id, ["language"] = language, ["title"] = $"Fixture {id}", ["source_url"] = $"https://example.org/{id}",
            ["article_id"] = id.Split(':')[1], ["revision_id"] = "70" + id.Split(':')[1], ["theme"] = "astronomy", ["paragraph_index"] = 1,
            ["text"] = text, ["text_sha256"] = Sha(text),
        };
        if (change is { } c)
        {
            if (c.Value is null) line.Remove(c.Field);
            else line[c.Field] = c.Value;
        }

        return JsonSerializer.Serialize(line);
    }

    public static string[] Lines(int count) =>
        [.. Enumerable.Range(1, count).Select(i => Line($"{(i % 2 == 1 ? "en" : "pt")}:{i}:0:f{i}", i % 2 == 1 ? "en" : "pt", $"Fixture passage number {i} written for tests."))];

    /// <summary>Writes corpus.jsonl, a matching manifest.json and, optionally, an example file to a new temporary folder.</summary>
    public static string Write(IReadOnlyList<string> lines, string? examples = null)
    {
        var directory = Directory.CreateTempSubdirectory("lab005-corpus-").FullName;
        var corpus = string.Join('\n', lines) + "\n";
        File.WriteAllText(Path.Combine(directory, "corpus.jsonl"), corpus, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(directory, "manifest.json"), JsonSerializer.Serialize(new
        {
            sha256 = Sha(corpus), source = "wikipedia-revisions", snapshot = "2025-01-01T00:00:00Z", revision = new string('c', 64), count = lines.Count,
        }));
        if (examples is not null) File.WriteAllText(Path.Combine(directory, ExampleSearchesReader.FileName), examples);
        return directory;
    }
}
