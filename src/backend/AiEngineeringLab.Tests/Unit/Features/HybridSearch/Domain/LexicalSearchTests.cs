using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using static AiEngineeringLab.Tests.TestSupport.Features.HybridSearch.HybridCorpusFixture;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Domain;

/// <summary>The passages were written for these tests; no Wikipedia text is used.</summary>
public sealed class LexicalSearchTests
{
    private const double K1 = 1.2;
    private const double B = 0.75;

    // ---- Word extraction (LAB-002's policy) ----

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

    // ---- BM25 against an independent calculation of the formula ----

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
    public void Bm25_ASearchWithoutWords_GivesAnEmptyList() =>
        Assert.Empty(LexicalSearch.Score("!!! ???", Fixture, K1, B).Ranked);

    [Theory]
    [InlineData(1, 0.45)]
    [InlineData(3, 0.71)]
    [InlineData(10, 0.89)]
    public void Bm25_Saturation_InAPassageOfAverageLength(int termFrequency, double factorOfIdf) =>
        Assert.Equal(factorOfIdf, Math.Round(LexicalSearch.WordScore(1, termFrequency, 10, 10, K1, B), 2), 1e-12);
}
