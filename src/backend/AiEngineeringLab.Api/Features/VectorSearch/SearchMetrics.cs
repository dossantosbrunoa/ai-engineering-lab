using System.Text.Json;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;

namespace AiEngineeringLab.Api.Features.VectorSearch;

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

/// <summary>Reads PostgreSQL's EXPLAIN (FORMAT JSON) output to find how a search was actually executed.</summary>
public static class SearchPlanReader
{
    public const string HnswIndexUsed = "hnswIndex";
    public const string IvfflatIndexUsed = "ivfflatIndex";
    public const string SequentialScan = "sequentialScan";
    public const string Other = "other";

    /// <summary>"hnswIndex", "ivfflatIndex", "sequentialScan" (every row checked) or "other".</summary>
    public static string MethodUsed(string explainJson)
    {
        using var document = JsonDocument.Parse(explainJson);
        var nodes = new List<JsonElement>();
        foreach (var item in document.RootElement.EnumerateArray())
        {
            if (item.TryGetProperty("Plan", out var plan)) Collect(plan, nodes);
        }

        string? IndexName(JsonElement node) => node.TryGetProperty("Index Name", out var name) ? name.GetString() : null;
        string? NodeType(JsonElement node) => node.TryGetProperty("Node Type", out var type) ? type.GetString() : null;
        string? Relation(JsonElement node) => node.TryGetProperty("Relation Name", out var relation) ? relation.GetString() : null;

        var onRecords = nodes.Where(node => Relation(node) == VectorSearchDbContext.RecordsTable).ToList();
        if (onRecords.Any(node => IndexName(node) == VectorSearchDbContext.HnswIndex)) return HnswIndexUsed;
        if (onRecords.Any(node => IndexName(node) == VectorSearchDbContext.IvfflatIndex)) return IvfflatIndexUsed;
        if (onRecords.Count > 0 && onRecords.All(node => NodeType(node) == "Seq Scan")) return SequentialScan;
        return Other;
    }

    /// <summary>The method a plan must show for a search to count as that method.</summary>
    public static string Expected(string method) => method switch
    {
        VectorSearchMethods.Hnsw => HnswIndexUsed,
        VectorSearchMethods.IvfFlat => IvfflatIndexUsed,
        _ => SequentialScan,
    };

    private static void Collect(JsonElement node, List<JsonElement> nodes)
    {
        nodes.Add(node);
        if (!node.TryGetProperty("Plans", out var children)) return;
        foreach (var child in children.EnumerateArray()) Collect(child, nodes);
    }
}
