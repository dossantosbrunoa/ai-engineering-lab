using AiEngineeringLab.Domain.HybridSearch;
using AiEngineeringLab.Domain.WikipediaCorpus;
using AiEngineeringLab.Infrastructure.Files.Wikipedia.HybridSearch;
using AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Infrastructure.Files.Wikipedia.HybridSearch;

public sealed class CorpusReaderTests
{
    [Fact]
    public void Corpus_ReadsTheNewFields()
    {
        var (passages, reason) = CorpusReader.Parse(string.Join('\n', HybridCorpusFixture.Lines(20)), 20, "dataset", "snapshot");

        Assert.Null(reason);
        Assert.Equal(20, passages!.Count);
        Assert.Equal(
            new PassageSource("en:1:0:f1", "1", "Fixture en:1:0:f1", "https://example.org/en:1:0:f1", "en", "astronomy", 1, "dataset", "snapshot", "701"),
            passages[0].Source);
        Assert.Equal(("Fixture passage number 1 written for tests.", 0L), (passages[0].Content, passages[0].Id));
    }

    [Theory]
    [InlineData("revision_id", null, "line")]
    [InlineData("theme", "cooking", "line")]
    [InlineData("paragraph_index", -1, "line")]
    [InlineData("language", "fr", "language")]
    public void Corpus_RejectsInvalidLines(string field, object? value, string reason)
    {
        var lines = HybridCorpusFixture.Lines(20);
        lines[3] = HybridCorpusFixture.Line("en:4:0:d", "en", "Fixture passage four.", change: (field, value));

        Assert.Equal(reason, CorpusReader.Parse(string.Join('\n', lines), 20, "dataset", "snapshot").Reason);
    }

    [Fact]
    public void Corpus_NeedsAtLeast20Passages() =>
        Assert.Equal(CorpusProblems.InvalidCount, CorpusReader.Parse(string.Join('\n', HybridCorpusFixture.Lines(19)), 19, "dataset", "snapshot").Reason);
}
