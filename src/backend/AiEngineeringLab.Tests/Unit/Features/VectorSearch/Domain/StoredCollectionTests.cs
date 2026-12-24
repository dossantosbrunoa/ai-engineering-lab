using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Domain;

public sealed class StoredCollectionTests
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
}
