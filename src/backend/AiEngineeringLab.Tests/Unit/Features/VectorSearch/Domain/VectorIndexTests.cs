using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Domain;

public sealed class VectorIndexTests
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
