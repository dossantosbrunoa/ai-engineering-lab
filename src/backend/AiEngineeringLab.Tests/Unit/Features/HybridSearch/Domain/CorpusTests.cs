using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using static AiEngineeringLab.Tests.TestSupport.Features.HybridSearch.HybridCorpusFixture;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Domain;

public sealed class CorpusTests
{
    [Fact]
    public void Corpus_MissingFrom_KeepsTheCorpusOrder()
    {
        var corpus = new Corpus("sha", "fixture", "fixture", "1", [Passage("a", "one"), Passage("b", "two"), Passage("c", "three"), Passage("d", "four")]);

        Assert.Equal(["a", "c", "d"], corpus.MissingFrom(new HashSet<string> { "b" }).Select(passage => passage.SourceId));
    }
}
