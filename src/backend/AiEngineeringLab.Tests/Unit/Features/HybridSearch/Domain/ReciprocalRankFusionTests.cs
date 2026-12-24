using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Domain;

public sealed class ReciprocalRankFusionTests
{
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
}
