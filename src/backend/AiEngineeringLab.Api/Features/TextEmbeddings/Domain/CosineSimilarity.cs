namespace AiEngineeringLab.Api.Features.TextEmbeddings.Domain;

/// <summary>
/// Cosine similarity: how close the directions of two vectors are, from -1 (opposite) to 1 (same direction).
/// It is the dot product divided by the product of the two lengths, so the lengths themselves do not matter.
/// </summary>
public static class CosineSimilarity
{
    // Rounding in double arithmetic can give a result a tiny bit above 1 or below -1 for (almost) parallel
    // vectors. Only an overshoot this small is treated as rounding; anything larger means a bug.
    private const double RoundingTolerance = 1e-9;

    /// <summary>
    /// cos(A, B) = sum(A[i] * B[i]) / (sqrt(sum(A[i]^2)) * sqrt(sum(B[i]^2))), accumulated in double.
    /// Throws for vectors of different lengths, empty vectors, zero vectors and non-finite values.
    /// </summary>
    public static double Calculate(IReadOnlyList<float> a, IReadOnlyList<float> b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        if (a.Count != b.Count) throw new ArgumentException("The vectors must have the same number of dimensions.");
        if (a.Count == 0) throw new ArgumentException("The vectors must not be empty.");

        double dot = 0, squaredLengthA = 0, squaredLengthB = 0;
        for (var i = 0; i < a.Count; i++)
        {
            double x = a[i], y = b[i];
            if (!double.IsFinite(x) || !double.IsFinite(y)) throw new ArgumentException("The vectors must contain only finite numbers.");
            dot += x * y;
            squaredLengthA += x * x;
            squaredLengthB += y * y;
        }

        if (squaredLengthA == 0 || squaredLengthB == 0) throw new ArgumentException("A vector of zeros has no direction.");

        var similarity = dot / (Math.Sqrt(squaredLengthA) * Math.Sqrt(squaredLengthB));
        if (Math.Abs(similarity) > 1 + RoundingTolerance)
        {
            throw new InvalidOperationException("The cosine similarity is outside [-1, 1].");
        }

        return Math.Clamp(similarity, -1, 1);
    }
}
