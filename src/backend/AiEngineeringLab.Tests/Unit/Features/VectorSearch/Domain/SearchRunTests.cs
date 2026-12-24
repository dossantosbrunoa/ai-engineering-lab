using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using static AiEngineeringLab.Tests.TestSupport.Features.VectorSearch.SearchRunBuilder;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Domain;

public sealed class SearchRunTests
{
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
    public void Neighbor_ShowsOnlyTheStartOfItsText()
    {
        static Neighbor Found(string content) => new(1, "seed", content, null, 0.1);
        Assert.Equal("short", Found("short").TextStart);
        Assert.Equal(Neighbor.TextStartLength, Found(new string('a', Neighbor.TextStartLength + 1)).TextStart.Length);
    }
}
