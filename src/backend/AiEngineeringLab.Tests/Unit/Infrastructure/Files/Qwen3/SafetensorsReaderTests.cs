using System.Runtime.InteropServices;
using AiEngineeringLab.Application.UseCases.TokenEmbeddings;
using AiEngineeringLab.Domain.TokenEmbeddings;
using AiEngineeringLab.Infrastructure.Files.Qwen3;
using static AiEngineeringLab.Tests.TestSupport.Features.TokenEmbeddings.TokenEmbeddingsFixtures;

namespace AiEngineeringLab.Tests.Unit.Infrastructure.Files.Qwen3;

public sealed class SafetensorsReaderTests
{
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
}
