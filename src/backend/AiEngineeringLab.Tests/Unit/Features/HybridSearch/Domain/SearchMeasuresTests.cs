using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Domain;

public sealed class SearchMeasuresTests
{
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
}
