using AiEngineeringLab.Infrastructure.Files.Wikipedia;
using AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

namespace AiEngineeringLab.Tests.Unit.Infrastructure.Files.Wikipedia;

public sealed class CorpusFilesTests
{
    private static Task<CorpusFilesResult> Read(string directory) => CorpusFiles.ReadAsync(directory, CancellationToken.None);

    [Fact]
    public async Task Read_ReturnsTheWholeTextAndTheManifest()
    {
        var directory = CorpusFixture.Write(CorpusFixture.Lines(3));

        var files = await Read(directory);

        Assert.Null(files.Reason);
        Assert.Equal(await File.ReadAllTextAsync(Path.Combine(directory, "corpus.jsonl")), files.Content);
        Assert.Equal((3, "fixture/source", "20240101"), (files.Manifest!.Count, files.Manifest.Source, files.Manifest.Snapshot));
        Assert.Equal(CorpusFiles.Sha256(await File.ReadAllBytesAsync(Path.Combine(directory, "corpus.jsonl"))), files.Manifest.Sha256);
    }

    [Theory]
    [InlineData("manifest.json")]
    [InlineData("corpus.jsonl")]
    public async Task Read_AMissingFile_IsNotAnInvalidOne(string file)
    {
        var directory = CorpusFixture.Write(CorpusFixture.Lines(2));
        File.Delete(Path.Combine(directory, file));

        Assert.Equal(new CorpusFilesResult(null, null, null), await Read(directory));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("null")]
    public async Task Read_RejectsAnInvalidManifest(string manifest)
    {
        var directory = CorpusFixture.Write(CorpusFixture.Lines(2));
        await File.WriteAllTextAsync(Path.Combine(directory, "manifest.json"), manifest);

        Assert.Equal(new CorpusFilesResult(null, null, "manifest"), await Read(directory));
    }

    [Fact]
    public async Task Read_RejectsAChangedCorpus()
    {
        var directory = CorpusFixture.Write(CorpusFixture.Lines(2));
        await File.AppendAllTextAsync(Path.Combine(directory, "corpus.jsonl"), " ");

        Assert.Equal(new CorpusFilesResult(null, null, "checksum"), await Read(directory));
    }
}
