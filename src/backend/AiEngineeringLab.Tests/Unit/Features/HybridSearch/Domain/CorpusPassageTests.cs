using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using static AiEngineeringLab.Tests.TestSupport.Features.HybridSearch.HybridCorpusFixture;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Domain;

public sealed class CorpusPassageTests
{
    [Fact]
    public void TextStart_NeverEndsInTheMiddleOfASurrogatePair()
    {
        // 299 letters, then an emoji (two UTF-16 units) across the 300-unit limit.
        var content = new string('a', 299) + "😀" + "tail";

        var start = Passage("a", content).TextStart;

        Assert.Equal(new string('a', 299), start);
        Assert.False(SearchTextRules.HasLoneSurrogate(start));
        Assert.Equal(300, Passage("a", new string('a', 300) + "😀").TextStart.Length);
    }
}
