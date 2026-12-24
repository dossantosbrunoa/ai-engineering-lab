namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>
/// One executed search: the method asked for, how PostgreSQL executed it (read from the plan), the neighbors found,
/// closest first, and the time of each timed run. The recall and the tie rule compare it with an exact search of the
/// same text that read K + 1 neighbors, ordered by distance and then by record ID.
/// </summary>
public sealed record SearchRun(
    string Method, string MethodUsed, IReadOnlyList<Neighbor> Neighbors, IReadOnlyList<double> TimedRunsMilliseconds)
{
    // How PostgreSQL can execute a search (MethodUsed). A sequential scan checks every row.
    public const string HnswIndex = "hnswIndex";
    public const string IvfflatIndex = "ivfflatIndex";
    public const string SequentialScan = "sequentialScan";
    public const string OtherPlan = "other";

    /// <summary>Each method runs once untimed, then this many timed runs; the median is reported.</summary>
    public const int TimedRuns = 5;

    /// <summary>Distances this close are treated as equal when checking for a tie at the boundary of the exact list.</summary>
    public const double TieTolerance = 1e-9;

    public bool IsApproximate => Method != VectorSearchMethods.Exact;

    /// <summary>True when the plan shows what this method must use to count as that method.</summary>
    public bool PlanMatches => MethodUsed == Method switch
    {
        VectorSearchMethods.Hnsw => HnswIndex,
        VectorSearchMethods.IvfFlat => IvfflatIndex,
        _ => SequentialScan,
    };

    /// <summary>
    /// recall@K = |approximate IDs ∩ exact IDs| / min(K, stored records). Throws when the denominator is zero.
    /// </summary>
    public double Recall(SearchRun exact, int k, int records)
    {
        var denominator = Math.Min(k, records);
        if (denominator <= 0) throw new ArgumentException("Recall is undefined when there are no neighbors to find.");
        var exactIds = exact.Neighbors.Take(denominator).Select(neighbor => neighbor.Id).ToHashSet();
        return Neighbors.Select(neighbor => neighbor.Id).Distinct().Count(exactIds.Contains) / (double)denominator;
    }

    /// <summary>The IDs of the first K exact neighbors (in exact order) that this search did not return.</summary>
    public IReadOnlyList<long> Missed(SearchRun exact, int k)
    {
        var found = Neighbors.Select(neighbor => neighbor.Id).ToHashSet();
        return [.. exact.Neighbors.Take(k).Select(neighbor => neighbor.Id).Where(id => !found.Contains(id))];
    }

    /// <summary>
    /// The tie rule, for an exact search that read K + 1 neighbors. When the (K + 1)-th has the same distance as the
    /// K-th, another set of K neighbors is equally exact, so an approximate method may lose recall only because of the
    /// tie. The lab then shows a note instead of changing the recall.
    /// </summary>
    public bool HasBoundaryTie(int k) =>
        Neighbors.Count > k && Math.Abs(Neighbors[k].Distance - Neighbors[k - 1].Distance) <= TieTolerance;

    /// <summary>The middle value of the timed runs (the mean of the two middle values for an even count).</summary>
    public double Median()
    {
        if (TimedRunsMilliseconds.Count == 0) throw new InvalidOperationException("The median of no values is undefined.");
        var sorted = TimedRunsMilliseconds.Order().ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}

/// <summary>
/// One stored record found by a search, with its cosine distance to the search text. <c>Source</c> is null when the
/// record has no complete attribution.
/// </summary>
public sealed record Neighbor(long Id, string Kind, string Content, RecordSource? Source, double Distance)
{
    /// <summary>Characters of a stored passage shown with each result; the title links to the whole article.</summary>
    public const int TextStartLength = 300;

    public string TextStart => Content.Length <= TextStartLength ? Content : Content[..TextStartLength];
}
