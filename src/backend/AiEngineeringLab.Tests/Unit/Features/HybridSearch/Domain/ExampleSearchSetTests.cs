using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Domain;

public sealed class ExampleSearchSetTests
{
    private static readonly string Sha = new('a', 64);

    [Fact]
    public void ExampleFile_IsCheckedAgainstTheStoredCollection()
    {
        var set = new ExampleSearchSet(Sha, [new ExampleSearch("e1", "one", "en", "exact", [new("en:1:0:x", 2)])]);

        Assert.Equal(ExampleSearchSet.CorpusMismatch, set.ProblemWith(new string('b', 64), new HashSet<string> { "en:1:0:x" }));
        Assert.Equal(ExampleSearchSet.UnknownPassage, set.ProblemWith(Sha, new HashSet<string>()));
        Assert.Null(set.ProblemWith(Sha.ToUpperInvariant(), new HashSet<string> { "en:1:0:x" }));
    }
}
