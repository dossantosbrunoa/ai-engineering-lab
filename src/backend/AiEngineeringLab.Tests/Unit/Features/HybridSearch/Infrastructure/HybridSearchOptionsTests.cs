using System.Text.Json;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Infrastructure;

public sealed class HybridSearchOptionsTests
{
    /// <summary>
    /// The API's settings point both labs to the shared corpus folder (ADR-014), the one that holds this lab's example
    /// searches. appsettings.json overrides the options' defaults at runtime, so it is checked on its own.
    /// </summary>
    [Fact]
    public void Appsettings_PointBothLabsToTheSharedCorpusFolder()
    {
        var path = RepositoryFiles.PathTo("src", "backend", "AiEngineeringLab.Api", "appsettings.json");
        using var settings = JsonDocument.Parse(File.ReadAllText(path));
        var hybrid = settings.RootElement.GetProperty("HybridSearch").GetProperty("CorpusDirectory").GetString();
        var vector = settings.RootElement.GetProperty("VectorSearch").GetProperty("CorpusDirectory").GetString();

        Assert.Equal(hybrid, vector);
        var folder = Path.GetFullPath(hybrid!, Path.GetDirectoryName(path)!);
        Assert.Equal("wikipedia", new DirectoryInfo(folder).Name);
        Assert.True(File.Exists(Path.Combine(folder, ExampleSearchesReader.FileName)));
    }
}
