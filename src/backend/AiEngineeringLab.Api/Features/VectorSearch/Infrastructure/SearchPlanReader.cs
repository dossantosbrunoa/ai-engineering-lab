using System.Text.Json;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;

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
