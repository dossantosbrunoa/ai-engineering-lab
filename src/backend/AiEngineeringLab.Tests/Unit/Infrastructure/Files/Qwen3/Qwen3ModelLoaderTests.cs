using AiEngineeringLab.Application.UseCases.TokenEmbeddings;
using AiEngineeringLab.Domain.TokenEmbeddings;
using AiEngineeringLab.Infrastructure.Files.Qwen3;
using static AiEngineeringLab.Tests.TestSupport.Features.TokenEmbeddings.TokenEmbeddingsFixtures;

namespace AiEngineeringLab.Tests.Unit.Infrastructure.Files.Qwen3;

public sealed class Qwen3ModelLoaderTests
{
    [Fact]
    public void EmbeddingRow_RejectsPaddingRows_AndNegativeIds()
    {
        var spec = TinySpec with { ValidIdCount = 500 };
        using var reader = SafetensorsReader.Open(Path.Combine(TinyFolder, "model.safetensors"));

        Assert.Equal(64, Qwen3ModelLoader.ReadEmbeddingRow(reader, spec, 499).Length);
        Assert.Throws<ArgumentOutOfRangeException>(() => Qwen3ModelLoader.ReadEmbeddingRow(reader, spec, 500));
        Assert.Throws<ArgumentOutOfRangeException>(() => Qwen3ModelLoader.ReadEmbeddingRow(reader, spec, -1));
    }

    [Fact]
    public void Config_AcceptsTheSupportedCheckpoint_AndRejectsAnyOther()
    {
        var real = Qwen3ModelLoader.ReadConfig(Path.Combine(TokenizerFolder, "config.json"), ModelSpec.Qwen3_0_6B_Base);
        Assert.Equal(1_000_000, real.RopeTheta);
        Assert.Equal(1e-6, real.RmsNormEpsilon);

        var exception = Assert.Throws<ModelFilesException>(() =>
            Qwen3ModelLoader.ReadConfig(Path.Combine(TinyFolder, "config.json"), ModelSpec.Qwen3_0_6B_Base));
        Assert.Equal("config", exception.Reason);

        var broken = Path.Combine(Directory.CreateTempSubdirectory("lab007-cfg-").FullName, "config.json");
        File.WriteAllText(broken, """{"model_type":"qwen3"}""");
        Assert.Equal("config", Assert.Throws<ModelFilesException>(() => Qwen3ModelLoader.ReadConfig(broken, ModelSpec.Qwen3_0_6B_Base)).Reason);
    }

    [Fact]
    public void RealCheckpointConfig_DoesNotRequireAnOutputHead()
    {
        // tie_word_embeddings is true: the checkpoint has no lm_head.weight, and the lab never reads one.
        using var config = ReadJson(Path.Combine(TokenizerFolder, "config.json"));
        Assert.True(config.RootElement.GetProperty("tie_word_embeddings").GetBoolean());
        Assert.Equal(ModelSpec.Qwen3_0_6B_Base.VocabularyRows, config.RootElement.GetProperty("vocab_size").GetInt32());
    }

    [Fact]
    public void Load_StopsWhenCancelled_AndChecksEveryTensorShape()
    {
        using var reader = SafetensorsReader.Open(Path.Combine(TinyFolder, "model.safetensors"));
        var config = Qwen3ModelLoader.ReadConfig(Path.Combine(TinyFolder, "config.json"), TinySpec);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => Qwen3ModelLoader.Load(reader, TinySpec, config, cancelled.Token));
        var wrongShape = TinySpec with { IntermediateSize = 64 };
        Assert.Equal("shape", Assert.Throws<ModelFilesException>(() => Qwen3ModelLoader.Load(reader, wrongShape, config, CancellationToken.None)).Reason);
    }
}
