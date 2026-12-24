using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.TokenEmbeddings.Domain;

public sealed class VectorComparisonTests
{
    [Fact]
    public void Cosine_IsOne_ForTheSameDirection_MinusOne_ForOpposite_AndZero_ForOrthogonal()
    {
        Assert.Equal(1.0, VectorComparison.Compare([1, 2, 3], [2, 4, 6]).Cosine!.Value, 12);
        Assert.Equal(-1.0, VectorComparison.Compare([1, 2, 3], [-1, -2, -3]).Cosine!.Value, 12);
        Assert.Equal(0.0, VectorComparison.Compare([1, 0], [0, 5]).Cosine!.Value, 12);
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
        Assert.False(VectorComparison.Compare([0f], [-0f]).ExactlyIdentical);
    }

    [Fact]
    public void MaxAbsDifference_IsTheLargestDifferenceBetweenCorrespondingNumbers()
    {
        Assert.Equal(4.5, VectorComparison.Compare([1f, -2f, 3f], [1.5f, 2.5f, 3f]).MaxAbsDifference);
        Assert.Throws<ArgumentException>(() => VectorComparison.Compare([1f], [1f, 2f]));
    }
}
