using AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files;
using static AiEngineeringLab.Tests.TestSupport.Features.TokenEmbeddings.TokenEmbeddingsFixtures;

namespace AiEngineeringLab.Tests.Unit.Features.TokenEmbeddings.Infrastructure.Files;

public sealed class QwenTokenizerLoaderTests
{
    [Fact]
    public void Load_RejectsATokenizerWithAnotherPreTokenizationRule()
    {
        var folder = Directory.CreateTempSubdirectory("lab007-tok-").FullName;
        foreach (var file in Directory.GetFiles(TokenizerFolder)) File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
        var json = File.ReadAllText(Path.Combine(folder, "tokenizer.json"));
        File.WriteAllText(Path.Combine(folder, "tokenizer.json"), json.Replace("\\\\p{N}|", "\\\\p{N}+|"));

        var exception = Assert.Throws<ModelFilesException>(() => QwenTokenizerLoader.Load(folder));
        Assert.Equal("tokenizer", exception.Reason);
    }
}
