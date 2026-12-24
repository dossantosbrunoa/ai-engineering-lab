using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.TokenEmbeddings.Domain;

public sealed class Bf16Tests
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
}
