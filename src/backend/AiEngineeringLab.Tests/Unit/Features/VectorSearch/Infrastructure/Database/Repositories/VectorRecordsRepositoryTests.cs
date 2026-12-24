using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Repositories;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Infrastructure.Database.Repositories;

public sealed class VectorRecordsRepositoryTests
{
    [Fact]
    public void SearchSql_UsesFixedIdentifiersCosineDistanceAndParameters()
    {
        var hnsw = VectorRecordsRepository.SearchSql("hnsw");
        Assert.Contains("ORDER BY embedding_hnsw <=> @query\n", hnsw);
        Assert.Contains("LIMIT @limit", hnsw);
        // The search text is not stored, so nothing is filtered out after the index scan.
        Assert.DoesNotContain("WHERE", hnsw);
        Assert.Contains("ORDER BY embedding_ivfflat <=> @query\n", VectorRecordsRepository.SearchSql("ivfflat"));
        // Only exact search breaks ties by ID: a second sort key would stop an index from being used.
        Assert.Contains("ORDER BY embedding_hnsw <=> @query, id", VectorRecordsRepository.SearchSql("exact"));
    }

    [Fact]
    public void PlannerSettings_ArePerMethod()
    {
        Assert.Equal([("enable_indexscan", "off")], VectorRecordsRepository.PlannerSettings("exact", 40, 1));
        Assert.Equal([("enable_seqscan", "off"), ("hnsw.ef_search", "41")], VectorRecordsRepository.PlannerSettings("hnsw", 41, 1));
        Assert.Equal([("enable_seqscan", "off"), ("ivfflat.probes", "3")], VectorRecordsRepository.PlannerSettings("ivfflat", 40, 3));
    }
}
