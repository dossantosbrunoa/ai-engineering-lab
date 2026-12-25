using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Application.UseCases.HybridSearch;
using AiEngineeringLab.Domain.HybridSearch;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Application.UseCases.HybridSearch;

public sealed class UsableExamplesServiceTests
{
    private readonly HybridSearchFakes lab = new();

    private async Task<(IReadOnlyList<string> Ids, string? Unavailable)> UsableExamples()
    {
        var stored = await lab.CollectionService.GetStoredAsync(CancellationToken.None);
        var (examples, unavailable) = await lab.UsableExamplesService.GetAsync(lab.ExampleSearches.Result, stored, CancellationToken.None);
        return ([.. examples.Select(example => example.Id)], unavailable);
    }

    [Fact]
    public async Task Examples_AreOfferedOnlyWithTheCompleteCollectionTheyWereJudgedFor()
    {
        Assert.Equal(ExampleSearchSet.CollectionNotReady, (await UsableExamples()).Unavailable);

        lab.Loaded();
        var (ids, unavailable) = await UsableExamples();
        Assert.Equal(["example-1"], ids);
        Assert.Null(unavailable);

        lab.ExampleSearches.Result = new ExampleLoadResult(lab.Examples with { CorpusSha256 = "another-corpus" }, null);
        Assert.Equal(ExampleSearchSet.CorpusMismatch, (await UsableExamples()).Unavailable);

        var unknown = lab.Examples.Examples[0] with { Judgments = [new JudgedPassage("not-stored", 2)] };
        lab.ExampleSearches.Result = new ExampleLoadResult(lab.Examples with { Examples = [unknown] }, null);
        Assert.Equal(ExampleSearchSet.UnknownPassage, (await UsableExamples()).Unavailable);

        lab.ExampleSearches.Result = new ExampleLoadResult(null, ExampleSearchSet.Invalid);
        Assert.Equal(ExampleSearchSet.Invalid, (await UsableExamples()).Unavailable);
    }
}
