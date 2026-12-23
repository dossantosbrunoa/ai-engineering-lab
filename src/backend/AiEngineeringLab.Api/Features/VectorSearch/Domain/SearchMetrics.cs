namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>The measurements shown for each method: recall, the tie note, the median time and the method actually used.</summary>
public static class SearchMetrics
{
    /// <summary>Distances this close are treated as equal when checking for a tie at the boundary of the exact list.</summary>
    public const double TieTolerance = 1e-9;

    /// <summary>
    /// recall@K = |approximate IDs ∩ exact IDs| / min(K, stored records). The exact list is the baseline of the same
    /// request, ordered by distance and then by record ID. Throws when the denominator is zero.
    /// </summary>
    public static double Recall(IReadOnlyCollection<long> exactIds, IReadOnlyCollection<long> approximateIds, int k, int records)
    {
        var denominator = Math.Min(k, records);
        if (denominator <= 0) throw new ArgumentException("Recall is undefined when there are no neighbors to find.");
        var exact = exactIds.Take(denominator).ToHashSet();
        return approximateIds.Distinct().Count(exact.Contains) / (double)denominator;
    }

    /// <summary>The exact neighbors (in exact order) that the approximate method did not return.</summary>
    public static IReadOnlyList<long> Missed(IReadOnlyList<long> exactIds, IReadOnlyCollection<long> approximateIds)
    {
        var found = approximateIds.ToHashSet();
        return [.. exactIds.Where(id => !found.Contains(id))];
    }

    /// <summary>
    /// The tie rule: the exact search reads K + 1 neighbors. When the (K + 1)-th has the same distance as the K-th,
    /// another set of K neighbors is equally exact, so an approximate method may lose recall only because of the tie.
    /// The lab then shows a note instead of changing the recall.
    /// </summary>
    public static bool HasBoundaryTie(IReadOnlyList<double> exactDistances, int k) =>
        exactDistances.Count > k && Math.Abs(exactDistances[k] - exactDistances[k - 1]) <= TieTolerance;

    /// <summary>The middle value of the timed runs (the mean of the two middle values for an even count).</summary>
    public static double Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0) throw new ArgumentException("The median of no values is undefined.");
        var sorted = values.Order().ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
