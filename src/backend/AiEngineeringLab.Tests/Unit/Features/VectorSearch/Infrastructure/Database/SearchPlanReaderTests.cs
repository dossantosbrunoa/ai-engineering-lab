using System.Text.Json;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Infrastructure.Database;

public sealed class SearchPlanReaderTests
{
    private static string Plan(string nodeType, string? indexName, string relation = "vector_records") =>
        JsonSerializer.Serialize(new[]
        {
            new
            {
                Plan = new Dictionary<string, object>
                {
                    ["Node Type"] = "Limit",
                    ["Plans"] = new[]
                    {
                        indexName is null
                            ? new Dictionary<string, object> { ["Node Type"] = nodeType, ["Relation Name"] = relation }
                            : new Dictionary<string, object> { ["Node Type"] = nodeType, ["Relation Name"] = relation, ["Index Name"] = indexName },
                    },
                },
            },
        });

    [Fact]
    public void PlanReader_NamesTheIndexOrTheSequentialScan()
    {
        Assert.Equal("hnswIndex", SearchPlanReader.MethodUsed(Plan("Index Scan", VectorSearchDbContext.HnswIndex)));
        Assert.Equal("ivfflatIndex", SearchPlanReader.MethodUsed(Plan("Index Scan", VectorSearchDbContext.IvfflatIndex)));
        Assert.Equal("sequentialScan", SearchPlanReader.MethodUsed(Plan("Seq Scan", null)));
        // Another index (for example the unique source ID index) is not a vector search.
        Assert.Equal("other", SearchPlanReader.MethodUsed(Plan("Index Scan", "ux_vector_records_source_id")));
    }
}
