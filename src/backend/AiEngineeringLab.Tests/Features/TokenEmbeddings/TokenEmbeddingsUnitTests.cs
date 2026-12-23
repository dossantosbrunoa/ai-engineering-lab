using System.Runtime.InteropServices;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Application;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files;
using static AiEngineeringLab.Tests.Features.TokenEmbeddings.TokenEmbeddingsFixtures;

namespace AiEngineeringLab.Tests.Features.TokenEmbeddings;

public sealed class TokenEmbeddingsUnitTests
{
    [Theory]
    [InlineData((ushort)0x0000, 0f)]
    [InlineData((ushort)0x3F80, 1f)]
    [InlineData((ushort)0xC000, -2f)]
    [InlineData((ushort)0x7F80, float.PositiveInfinity)]
    [InlineData((ushort)0xFF80, float.NegativeInfinity)]
    public void Bf16_WidensToTheSameFloat32Value(ushort bits, float expected) => Assert.Equal(expected, Bf16.ToSingle(bits));

    [Fact]
    public void Bf16_KeepsTheExactBits_ForNegativeZero_NaN_AndSubnormals()
    {
        foreach (ushort bits in new ushort[] { 0x8000, 0x7FC0, 0x0001, 0x807F, 0x3E4C })
        {
            Assert.Equal(bits << 16, BitConverter.SingleToInt32Bits(Bf16.ToSingle(bits)));
        }
        Assert.True(float.IsSubnormal(Bf16.ToSingle(0x0001)));
        Assert.True(float.IsNaN(Bf16.ToSingle(0x7FC0)));
    }

    [Fact]
    public void Widen_InBlocks_GivesExactlyTheBitsOfWideningEachValue_ForEveryLength()
    {
        var random = new Random(7);
        foreach (var length in new[] { 0, 1, 7, 8, 15, 16, 17, 31, 33, 100, 1024, 1027 })
        {
            var values = new ushort[length];
            for (var i = 0; i < length; i++) values[i] = (ushort)random.Next(0, 65536);
            var widened = Bf16.Widen(values);
            for (var i = 0; i < length; i++) Assert.Equal(values[i] << 16, BitConverter.SingleToInt32Bits(widened[i]));
        }
        // Every possible 16-bit pattern, NaNs and subnormals included.
        var all = Enumerable.Range(0, 65536).Select(bits => (ushort)bits).ToArray();
        var allWidened = Bf16.Widen(all);
        for (var bits = 0; bits < 65536; bits++) Assert.Equal(bits << 16, BitConverter.SingleToInt32Bits(allWidened[bits]));
    }

    [Fact]
    public void Cosine_IsOne_ForTheSameDirection_MinusOne_ForOpposite_AndZero_ForOrthogonal()
    {
        Assert.Equal(1.0, VectorComparison.Cosine([1, 2, 3], [2, 4, 6])!.Value, 12);
        Assert.Equal(-1.0, VectorComparison.Cosine([1, 2, 3], [-1, -2, -3])!.Value, 12);
        Assert.Equal(0.0, VectorComparison.Cosine([1, 0], [0, 5])!.Value, 12);
    }

    [Fact]
    public void Compare_ReportsAZeroVectorWithoutACosine()
    {
        var result = VectorComparison.Compare([0, 0, 0], [1, 2, 3]);

        Assert.Null(result.Cosine);
        Assert.True(result.ZeroVector);
        Assert.False(result.ExactlyIdentical);
        Assert.Equal(3.0, result.MaxAbsDifference);
    }

    [Fact]
    public void ExactlyIdentical_ComparesBits_NotRoundedValues()
    {
        float[] a = [1f, 2f, 3f];
        float[] almost = [1f, 2f, BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(3f) + 1)];

        Assert.True(VectorComparison.Compare(a, [1f, 2f, 3f]).ExactlyIdentical);
        var result = VectorComparison.Compare(a, almost);
        Assert.False(result.ExactlyIdentical);
        Assert.Equal(1.0, result.Cosine!.Value, 9); // rounds to 1, yet the vectors differ
        Assert.True(result.MaxAbsDifference > 0);
        // +0 and −0 are equal numbers with different bits: not "exactly identical".
        Assert.False(VectorComparison.ExactlyIdentical([0f], [-0f]));
    }

    [Fact]
    public void MaxAbsDifference_IsTheLargestDifferenceBetweenCorrespondingNumbers()
    {
        Assert.Equal(4.5, VectorComparison.MaxAbsDifference([1f, -2f, 3f], [1.5f, 2.5f, 3f]));
        Assert.Throws<ArgumentException>(() => VectorComparison.Compare([1f], [1f, 2f]));
    }

    private static TokenItem[] Tokens(params int[] ids) => [.. ids.Select((id, position) => new TokenItem(position, id, null))];

    [Fact]
    public void ReferencePosition_IsTheNearestEarlierDifferentToken_NeverPositionZero()
    {
        Assert.Equal(2, TokenEmbeddingsService.ReferencePosition(Tokens(10, 11, 12, 13), 3));
        // Repeated IDs are skipped.
        Assert.Equal(1, TokenEmbeddingsService.ReferencePosition(Tokens(10, 11, 13, 13), 3));
        // Position 0 is never the reference: the nearest later different token is used instead.
        Assert.Equal(2, TokenEmbeddingsService.ReferencePosition(Tokens(10, 13, 14), 1));
        // No other token except position 0: no reference.
        Assert.Null(TokenEmbeddingsService.ReferencePosition(Tokens(10, 13), 1));
        Assert.Null(TokenEmbeddingsService.ReferencePosition(Tokens(10, 13, 13), 1));
    }

    [Fact]
    public void ValidateTexts_ReportsEachSentence()
    {
        var codes = TokenEmbeddingsService.ValidateTexts(null, new string('a', TokenEmbeddingsLimits.MaxTextLength + 1));

        Assert.Equal(["TEXT_REQUIRED", "TEXT_TOO_LONG"], codes.Select(error => error.Code));
        Assert.Equal(["textA", "textB"], codes.Select(error => error.Field));
        Assert.Equal(TokenEmbeddingsLimits.MaxTextLength + 1, codes[1].Parameters!["actual"]);
        Assert.Empty(TokenEmbeddingsService.ValidateTexts("a", new string('a', TokenEmbeddingsLimits.MaxTextLength)));
        Assert.Equal(["TEXT_REQUIRED"], TokenEmbeddingsService.ValidateTexts("", "b").Select(error => error.Code));
    }

    // --- Safetensors reader -----------------------------------------------------------------------------------------

    private static byte[] Bf16Bytes(params ushort[] values) => MemoryMarshal.AsBytes(values.AsSpan()).ToArray();

    [Fact]
    public void Reader_ReadsTensorsAndRows_AtTheirOffsets()
    {
        var path = WriteSafetensors(
            """{"__metadata__":{"format":"pt"},"t":{"dtype":"BF16","shape":[2,3],"data_offsets":[0,12]},"n":{"dtype":"BF16","shape":[2],"data_offsets":[12,16]}}""",
            Bf16Bytes(0x3F80, 0x4000, 0x4040, 0x4080, 0x40A0, 0x40C0, 0xBF80, 0x0000));
        using var reader = SafetensorsReader.Open(path);

        Assert.Equal([1f, 2f, 3f, 4f, 5f, 6f], Bf16.Widen(reader.ReadBf16("t", 2, 3)));
        Assert.Equal([4f, 5f, 6f], Bf16.Widen(reader.ReadBf16Row("t", 1, 2, 3)));
        Assert.Equal([-1f, 0f], Bf16.Widen(reader.ReadBf16("n", 2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => reader.ReadBf16Row("t", 2, 2, 3));
    }

    [Theory]
    [InlineData("""{"t":{"dtype":"BF16","shape":[2],"data_offsets":[0,8]}}""", "offset")] // past the end of the data
    [InlineData("""{"t":{"dtype":"BF16","shape":[3],"data_offsets":[0,4]}}""", "shape")] // range does not match the shape
    [InlineData("""{"t":{"dtype":"BF16","shape":[-1],"data_offsets":[0,4]}}""", "shape")]
    [InlineData("""{"t":{"dtype":"BF16","shape":[2],"data_offsets":[4,0]}}""", "offset")]
    [InlineData("""{"t":{"dtype":"BF16","shape":[2]}}""", "header")]
    [InlineData("""not json""", "header")]
    [InlineData("""[1,2]""", "header")]
    public void Reader_RejectsMalformedHeaders(string header, string reason)
    {
        var path = WriteSafetensors(header, Bf16Bytes(1, 2));

        var exception = Assert.Throws<ModelFilesException>(() => SafetensorsReader.Open(path));
        Assert.Equal("MODEL_FILES_INVALID", exception.Code);
        Assert.Equal(reason, exception.Reason);
    }

    [Fact]
    public void Reader_RejectsAHeaderLengthLongerThanTheFile_AndATruncatedFile()
    {
        var tooLong = WriteSafetensors("{}", [], declaredHeaderLength: 10_000);
        Assert.Equal("header", Assert.Throws<ModelFilesException>(() => SafetensorsReader.Open(tooLong)).Reason);

        var truncated = Path.Combine(Directory.CreateTempSubdirectory("lab007-st-").FullName, "model.safetensors");
        File.WriteAllBytes(truncated, [1, 2, 3]);
        Assert.Equal("header", Assert.Throws<ModelFilesException>(() => SafetensorsReader.Open(truncated)).Reason);
    }

    [Fact]
    public void Reader_RejectsAWrongDtype_AWrongShape_AndAMissingTensor()
    {
        var path = WriteSafetensors(
            """{"f":{"dtype":"F32","shape":[1],"data_offsets":[0,4]},"b":{"dtype":"BF16","shape":[2],"data_offsets":[4,8]}}""",
            Bf16Bytes(0, 0x3F80, 1, 2));
        using var reader = SafetensorsReader.Open(path);

        Assert.Equal("dtype", Assert.Throws<ModelFilesException>(() => reader.ReadBf16("f", 1)).Reason);
        Assert.Equal("shape", Assert.Throws<ModelFilesException>(() => reader.ReadBf16("b", 1, 2)).Reason);
        Assert.Equal("header", Assert.Throws<ModelFilesException>(() => reader.ReadBf16("lm_head.weight", 2)).Reason);
    }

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
}
