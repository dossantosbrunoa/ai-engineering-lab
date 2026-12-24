using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Domain;

public sealed class CorpusTests
{
    [Fact]
    public void Corpus_MissingFrom_KeepsTheCorpusOrder()
    {
        static CorpusPassage Passage(string id) => new(new RecordSource(id, "1", "Fixture", "https://example.org", "en", "fixture", "1", "1"), "text");
        var corpus = new Corpus("sha", "fixture", "1", "1", [Passage("c"), Passage("a"), Passage("b")]);

        Assert.Equal(["c", "b"], corpus.MissingFrom(new HashSet<string> { "a" }).Select(passage => passage.SourceId));
    }
}
