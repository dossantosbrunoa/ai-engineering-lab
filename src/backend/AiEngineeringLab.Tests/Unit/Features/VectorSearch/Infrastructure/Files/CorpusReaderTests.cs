using System.Text.Json;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Files;
using AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Infrastructure.Files;

public sealed class CorpusReaderTests
{
    private static Task<CorpusLoadResult> Load(string directory)
    {
        var reader = new CorpusReader(
            Options.Create(new VectorSearchOptions { CorpusDirectory = directory }),
            new TestEnvironment());
        return reader.LoadAsync(CancellationToken.None);
    }

    private sealed class TestEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Test";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    [Fact]
    public async Task Load_KeepsRecordsInOrderWithTheirAttribution()
    {
        var result = await Load(CorpusFixture.Write(CorpusFixture.Lines(4)));

        Assert.Null(result.ErrorCode);
        var corpus = result.Corpus!;
        Assert.Equal(["en:1:fixture1", "pt:2:fixture2", "en:3:fixture3", "pt:4:fixture4"], corpus.Passages.Select(passage => passage.SourceId));
        Assert.Equal(
            new RecordSource(
                "en:1:fixture1", "1", "Fixture en:1:fixture1", "https://example.org/en:1:fixture1", "en",
                "fixture/source", "20240101", "0123456789abcdef0123456789abcdef01234567"),
            corpus.Passages[0].Source);
        Assert.Equal(("fixture/source", "20240101", "0123456789abcdef0123456789abcdef01234567"), (corpus.Source, corpus.Snapshot, corpus.Revision));
    }

    [Fact]
    public async Task Load_MissingFolderIsCorpusMissing()
    {
        var result = await Load(Path.Combine(Path.GetTempPath(), "lab004-does-not-exist-" + Guid.NewGuid()));
        Assert.Equal(("CORPUS_MISSING", (string?)null), (result.ErrorCode, result.Reason));
    }

    [Fact]
    public async Task Load_RejectsAChangedFile()
    {
        var result = await Load(CorpusFixture.Write(CorpusFixture.Lines(2), manifestSha: new string('0', 64)));
        Assert.Equal(("CORPUS_INVALID", "checksum"), (result.ErrorCode, result.Reason));
    }

    [Fact]
    public async Task Load_RejectsWrongCountDuplicateLanguageAndTextHash()
    {
        Assert.Equal("count", (await Load(CorpusFixture.Write(CorpusFixture.Lines(2), manifestCount: 3))).Reason);

        var line = CorpusFixture.Line("en:1:a", "en", "Same text.");
        Assert.Equal("duplicate", (await Load(CorpusFixture.Write([line, line]))).Reason);
        Assert.Equal("language", (await Load(CorpusFixture.Write([CorpusFixture.Line("es:1:a", "es", "Texto.")]))).Reason);
        Assert.Equal("checksum", (await Load(CorpusFixture.Write([CorpusFixture.Line("en:1:a", "en", "Text.", new string('a', 64))]))).Reason);
        Assert.Equal("line", (await Load(CorpusFixture.Write(["{\"id\":\"en:1:a\"}"]))).Reason);
        Assert.Equal("line", (await Load(CorpusFixture.Write(["not json"]))).Reason);
    }

    [Fact]
    public void DefaultDirectory_IsTheDatasetFolderOfTheRepository()
    {
        // On the host, the content root is the API project folder (src/backend/AiEngineeringLab.Api).
        var reader = new CorpusReader(
            Options.Create(new VectorSearchOptions()),
            new TestEnvironment { ContentRootPath = RepositoryFiles.PathTo("src", "backend", "AiEngineeringLab.Api") });

        // The corpus shared with LAB-005 (ADR-014): both labs read the same folder.
        var expected = RepositoryFiles.PathTo("datasets", "wikipedia");
        Assert.Equal(Path.TrimEndingDirectorySeparator(expected), Path.TrimEndingDirectorySeparator(reader.Directory));
        Assert.True(File.Exists(Path.Combine(reader.Directory, "prepare_corpus.mjs")));
        Assert.Equal(
            new VectorSearchOptions().CorpusDirectory,
            new AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.HybridSearchOptions().CorpusDirectory);
    }

    [Fact]
    public void ALineOfTheSharedCorpus_IsRead_WithTheFieldsThisLabDoesNotUseIgnored()
    {
        // A line in the format of datasets/wikipedia/prepare_corpus.mjs, with a project-written text.
        const string text = "A project-written passage in the format of the shared corpus.";
        var line = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["id"] = "en:3383:0:0123456789abcdef",
            ["language"] = "en",
            ["title"] = "Brazil",
            ["source_url"] = "https://en.wikipedia.org/w/index.php?oldid=1265969125",
            ["article_id"] = "3383",
            ["revision_id"] = "1265969125",
            ["paragraph_index"] = 0,
            ["theme"] = "geography",
            ["text"] = text,
            ["text_sha256"] = CorpusFixture.Sha(text),
        });

        var (passages, reason) = CorpusReader.Parse(line + "\n", 1, "source", "snapshot", "revision");

        Assert.Null(reason);
        var passage = Assert.Single(passages!);
        Assert.Equal(("en:3383:0:0123456789abcdef", "Brazil", "3383", text), (passage.SourceId, passage.Source.Title, passage.Source.ArticleId, passage.Content));
    }
}
