using System.Text.Json;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Tests.Features.HybridSearch;

/// <summary>
/// The introductory text shows a fixed example stored in the frontend (aboutExamples.json): an RRF figure with two
/// small lists and the BM25 saturation values. These tests compute every value with the lab's own functions, so the
/// text cannot say something the code would not produce.
/// </summary>
public sealed class HybridSearchAboutExamplesTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record Combined(string Id, int? LexicalRank, int? VectorRank, int[] Denominators, double Score);

    private sealed record Rrf(int Constant, string[] Lexical, string[] Vector, Combined[] Combined);

    private sealed record Saturation(double K1, double B, SaturationValue[] Values);

    private sealed record SaturationValue(int TermFrequency, double Factor);

    private sealed record Examples(Rrf Rrf, Saturation Saturation);

    private static Examples Read() => JsonSerializer.Deserialize<Examples>(
        File.ReadAllText(HybridSearchUnitTests.RepositoryFile("src", "frontend", "src", "features", "hybrid-search", "aboutExamples.json")), Json)!;

    [Fact]
    public void RrfFigure_MatchesTheLabsFusion()
    {
        var examples = Read();
        Assert.Equal(HybridSearchLimits.RrfConstant, examples.Rrf.Constant);

        var fused = ReciprocalRankFusion.Fuse(examples.Rrf.Lexical, examples.Rrf.Vector, examples.Rrf.Constant);

        Assert.Equal(examples.Rrf.Combined.Select(item => item.Id), fused.Select(item => item.SourceId));
        foreach (var (shown, computed) in examples.Rrf.Combined.Zip(fused))
        {
            Assert.Equal(shown.Score, Math.Round(computed.Score, 4), 1e-12);
            Assert.Equal((shown.LexicalRank, shown.VectorRank), (computed.LexicalRank, computed.VectorRank));
            // The figure writes each list's value as 1/denominator, lexical first: 60 + the position in that list.
            int[] denominators = [.. new[] { computed.LexicalRank, computed.VectorRank }.OfType<int>().Select(rank => examples.Rrf.Constant + rank)];
            Assert.Equal(denominators, shown.Denominators);
            Assert.Equal(computed.Score, shown.Denominators.Sum(denominator => ReciprocalRankFusion.Contribution(denominator - examples.Rrf.Constant, examples.Rrf.Constant)), 1e-15);
        }
    }

    [Fact]
    public void SaturationValues_MatchTheLabsBm25_InAPassageOfAverageLength()
    {
        var saturation = Read().Saturation;
        Assert.Equal((HybridSearchLimits.K1, HybridSearchLimits.B), (saturation.K1, saturation.B));

        Assert.Equal([1, 3, 10], saturation.Values.Select(value => value.TermFrequency));
        foreach (var value in saturation.Values)
        {
            // With IDF = 1 the word score is the factor of IDF; length = average length removes b's effect.
            var factor = LexicalSearch.WordScore(1, value.TermFrequency, 50, 50, saturation.K1, saturation.B);
            Assert.Equal(value.Factor, Math.Round(factor, 2), 1e-12);
            Assert.True(factor < 1);
        }
    }
}
