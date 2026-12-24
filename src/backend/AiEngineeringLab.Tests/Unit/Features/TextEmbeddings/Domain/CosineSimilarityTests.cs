using AiEngineeringLab.Api.Features.TextEmbeddings.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.TextEmbeddings.Domain;

public sealed class CosineSimilarityTests
{
    private const double Tolerance = 1e-12;

    [Fact]
    public void IdenticalVectors_Return1() =>
        Assert.Equal(1, CosineSimilarity.Calculate([0.3f, -0.4f, 1.2f], [0.3f, -0.4f, 1.2f]), Tolerance);

    [Fact]
    public void OrthogonalVectors_Return0() =>
        Assert.Equal(0, CosineSimilarity.Calculate([1f, 0f], [0f, 1f]), Tolerance);

    [Fact]
    public void OppositeVectors_ReturnMinus1() =>
        Assert.Equal(-1, CosineSimilarity.Calculate([1f, 2f, 3f], [-1f, -2f, -3f]), Tolerance);

    [Fact]
    public void SameDirectionWithDifferentLength_Return1() =>
        Assert.Equal(1, CosineSimilarity.Calculate([1f, 2f], [10f, 20f]), Tolerance);

    [Fact]
    public void KnownAngle_ReturnsItsCosine()
    {
        // 3-4-5 triangle: the angle between (1, 0) and (3, 4) has cosine 3/5.
        Assert.Equal(0.6, CosineSimilarity.Calculate([1f, 0f], [3f, 4f]), Tolerance);
    }

    [Fact]
    public void IsSymmetric()
    {
        float[] a = [0.12f, -0.5f, 0.33f, 0.9f];
        float[] b = [-0.7f, 0.2f, 0.05f, 0.41f];
        Assert.Equal(CosineSimilarity.Calculate(a, b), CosineSimilarity.Calculate(b, a), Tolerance);
    }

    [Fact]
    public void RoundingAbove1_IsClampedTo1()
    {
        // With these values, the same double arithmetic gives 1.0000000000000002 before the clamp.
        float[] a = [-0.94f, -0.56f];
        double squaredLength = 0;
        foreach (double x in a) squaredLength += x * x;
        Assert.True(squaredLength / (Math.Sqrt(squaredLength) * Math.Sqrt(squaredLength)) > 1);

        Assert.Equal(1.0, CosineSimilarity.Calculate(a, a));
    }

    // The InvalidOperationException for a result clearly outside [-1, 1] guards against a bug in the formula; with
    // finite inputs the mathematics keeps the result within rounding of the range, so no input can reach it.
    [Fact]
    public void AlmostParallelVectors_StayWithinTheRange()
    {
        // Almost parallel vectors whose rounding could otherwise go a tiny bit above 1.
        float[] a = [0.1f, 0.2f, 0.3f, 0.4f, 0.5f, 0.6f, 0.7f];
        float[] b = a.Select(value => value * 3f).ToArray();
        var similarity = CosineSimilarity.Calculate(a, b);
        Assert.InRange(similarity, -1, 1);
        Assert.Equal(1, similarity, 1e-9);
    }

    [Fact]
    public void DifferentLengths_Throw() =>
        Assert.Throws<ArgumentException>(() => CosineSimilarity.Calculate([1f, 2f], [1f, 2f, 3f]));

    [Fact]
    public void EmptyVectors_Throw() => Assert.Throws<ArgumentException>(() => CosineSimilarity.Calculate([], []));

    [Fact]
    public void ZeroVector_Throws() => Assert.Throws<ArgumentException>(() => CosineSimilarity.Calculate([0f, 0f], [1f, 2f]));

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void NonFiniteValue_Throws(float value) =>
        Assert.Throws<ArgumentException>(() => CosineSimilarity.Calculate([1f, value], [1f, 2f]));
}
