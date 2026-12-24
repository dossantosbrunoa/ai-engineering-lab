namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

/// <summary>
/// The three comparisons this lab shows. They are calculated by the lab from the vectors; the model does not output
/// them. The cosine is the same formula as LAB-003's, in this slice's own copy (features do not import each other),
/// but it returns null for a zero vector instead of throwing.
/// </summary>
public sealed record VectorComparison(double? Cosine, bool ZeroVector, bool ExactlyIdentical, double MaxAbsDifference)
{
    public static VectorComparison Compare(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        if (a.Length != b.Length) throw new ArgumentException("The vectors must have the same number of dimensions.");
        var cosine = CalculateCosine(a, b);
        return new VectorComparison(cosine, cosine is null, HasSameBits(a, b), LargestDifference(a, b));
    }

    /// <summary>
    /// dot(a, b) / (‖a‖ × ‖b‖), accumulated in double precision from the float32 values; null when either vector has
    /// only zeros, because a zero vector has no direction.
    /// </summary>
    private static double? CalculateCosine(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        double dot = 0, squaredA = 0, squaredB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += (double)a[i] * b[i];
            squaredA += (double)a[i] * a[i];
            squaredB += (double)b[i] * b[i];
        }
        if (squaredA == 0 || squaredB == 0) return null;
        // Rounding can push the result a hair outside [−1, 1]; the true value never is.
        return Math.Clamp(dot / (Math.Sqrt(squaredA) * Math.Sqrt(squaredB)), -1.0, 1.0);
    }

    /// <summary>
    /// True when every float32 value has the same bit pattern. This, not a cosine rounded to 1, is what shows that two
    /// vectors are identical.
    /// </summary>
    private static bool HasSameBits(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        for (var i = 0; i < a.Length; i++)
        {
            if (BitConverter.SingleToInt32Bits(a[i]) != BitConverter.SingleToInt32Bits(b[i])) return false;
        }
        return true;
    }

    /// <summary>max_i |a_i − b_i|: the largest difference between corresponding numbers.</summary>
    private static double LargestDifference(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        double max = 0;
        for (var i = 0; i < a.Length; i++) max = Math.Max(max, Math.Abs((double)a[i] - b[i]));
        return max;
    }
}
