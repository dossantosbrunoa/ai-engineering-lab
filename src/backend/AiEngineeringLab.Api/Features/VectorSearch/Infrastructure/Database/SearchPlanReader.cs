using System.Text.Json;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;

/// <summary>Reads PostgreSQL's EXPLAIN (FORMAT JSON) output to find how a search was actually executed.</summary>
public static class SearchPlanReader
{
    /// <summary>One of the plan constants of <see cref="SearchRun"/>.</summary>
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
        if (onRecords.Any(node => IndexName(node) == VectorSearchDbContext.HnswIndex)) return SearchRun.HnswIndex;
        if (onRecords.Any(node => IndexName(node) == VectorSearchDbContext.IvfflatIndex)) return SearchRun.IvfflatIndex;
        if (onRecords.Count > 0 && onRecords.All(node => NodeType(node) == "Seq Scan")) return SearchRun.SequentialScan;
        return SearchRun.OtherPlan;
    }

    private static void Collect(JsonElement node, List<JsonElement> nodes)
    {
        nodes.Add(node);
        if (!node.TryGetProperty("Plans", out var children)) return;
        foreach (var child in children.EnumerateArray()) Collect(child, nodes);
    }
}
