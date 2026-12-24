using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Domain;

public sealed class ExampleSearchTests
{
    [Fact]
    public void Evaluate_CountsOnlyGrade2()
    {
        var example = new ExampleSearch("e", "text", "en", "exact", [new("b", 2), new("a", 1)]);

        var measures = example.Evaluate(5, ["a", "b"], ["a"], ["b", "a"]);

        Assert.Equal([1.0 / 5, 0, 1.0 / 5], measures.Select(measure => measure.Precision));
        Assert.Equal([0.5, 0, 1.0], measures.Select(measure => measure.ReciprocalRank!.Value));
        Assert.Equal(["lexical", "vector", "hybrid"], measures.Select(measure => measure.Method));
    }
}
