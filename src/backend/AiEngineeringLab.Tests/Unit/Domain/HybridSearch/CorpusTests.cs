using AiEngineeringLab.Domain.HybridSearch;
using static AiEngineeringLab.Tests.TestSupport.Features.HybridSearch.HybridCorpusFixture;

namespace AiEngineeringLab.Tests.Unit.Domain.HybridSearch;

public sealed class CorpusTests
{
    [Fact]
    public void Corpus_MissingFrom_KeepsTheCorpusOrder()
    {
        var corpus = new Corpus("sha", "fixture", "fixture", "1", [Passage("a", "one"), Passage("b", "two"), Passage("c", "three"), Passage("d", "four")]);

        Assert.Equal(["a", "c", "d"], corpus.MissingFrom(new HashSet<string> { "b" }).Select(passage => passage.SourceId));
    }
}
