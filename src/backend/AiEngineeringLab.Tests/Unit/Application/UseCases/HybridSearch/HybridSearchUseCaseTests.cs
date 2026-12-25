using AiEngineeringLab.Api.Features.HybridSearch;
using AiEngineeringLab.Application.UseCases.HybridSearch;
using AiEngineeringLab.Domain.HybridSearch;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Application.UseCases.HybridSearch;

public sealed class HybridSearchUseCaseTests
{
    private readonly HybridSearchFakes lab = new HybridSearchFakes().Loaded();

    public HybridSearchUseCaseTests() => lab.Passages.Nearest = ["c", "a", "b", "d", "e"];

    private async Task<SearchResult> Search(string text, int k) =>
        (await lab.SearchUseCase.SearchAsync(new SearchInput(text, k), CancellationToken.None)).Value!;

    [Fact]
    public async Task TheThreeLists_ComeFromTheSamePassages_AndTheHybridOneKeepsBothPositions()
    {
        var result = await Search("red planet", 2);

        // Only "a" has both words, so it is the first of the lexical list; the vector list is the one of the double.
        Assert.Equal((2, 5), (result.K, result.Passages));
        Assert.Equal("a", result.Lexical[0].Passage.SourceId);
        Assert.Equal(["red", "planet"], result.Lexical[0].MatchedWords);
        Assert.Equal([(1, "c"), (2, "a")], result.Vector.Select((item, index) => (index + 1, item.Passage.SourceId)));

        // "a" is first and second: 1/61 + 1/62, more than any other passage.
        var best = result.Hybrid[0].Fusion;
        Assert.Equal(("a", 1, 2), (best.SourceId, best.LexicalRank, best.VectorRank));
        Assert.Equal(1.0 / 61 + 1.0 / 62, best.Score, 12);
        Assert.Equal(2, result.Hybrid.Count);
    }

    [Fact]
    public async Task OnlyTheExactTextOfAnExample_IsEvaluated()
    {
        var evaluation = (await Search("red planet", 2)).Evaluation!;
        Assert.Equal("example-1", evaluation.Example.Id);
        Assert.Equal(3, evaluation.Measures.Count);

        Assert.Null((await Search("Red planet", 2)).Evaluation);
    }

    [Fact]
    public async Task UnusableExamples_NeverFailTheSearch()
    {
        lab.ExampleSearches.Result = new ExampleLoadResult(null, ExampleSearchSet.Missing);

        var result = await Search("red planet", 2);

        Assert.Equal(ExampleSearchSet.Missing, result.ExamplesUnavailable);
        Assert.Null(result.Evaluation);
        Assert.NotEmpty(result.Hybrid);
    }

    [Fact]
    public async Task ASearchThatCannotRun_ReturnsTheErrorOfTheRetrieval()
    {
        lab.Passages.Stored.RemoveAt(0);

        var outcome = await lab.SearchUseCase.SearchAsync(new SearchInput("red planet", 2), CancellationToken.None);

        Assert.Null(outcome.Value);
        Assert.Equal("COLLECTION_INCOMPLETE", outcome.Error?.Code);
        Assert.Equal((4, 5), (outcome.Error?.Parameters!["stored"], outcome.Error?.Parameters!["expected"]));
    }
}
