using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Domain;

public sealed class StoredCollectionTests
{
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
}
