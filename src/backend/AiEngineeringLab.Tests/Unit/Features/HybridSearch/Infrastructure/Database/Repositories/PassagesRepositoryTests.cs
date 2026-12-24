using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Repositories;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Infrastructure.Database.Repositories;

public sealed class PassagesRepositoryTests
{
    [Fact]
    public void LexicalSql_ReadsEveryPassageInAFixedOrder_WithoutTheEmbedding()
    {
        Assert.EndsWith("FROM hybrid_search.passages ORDER BY source_id", PassagesRepository.LexicalSql);
        Assert.DoesNotContain("embedding", PassagesRepository.LexicalSql);
    }

    [Fact]
    public void VectorSql_IsAnExactSearchWithParametersAndTiesInAFixedOrder()
    {
        Assert.EndsWith(
            "FROM hybrid_search.passages\nORDER BY embedding <=> @query, source_id\nLIMIT @limit", PassagesRepository.VectorSql);
        Assert.DoesNotContain("WHERE", PassagesRepository.VectorSql);
    }
}
