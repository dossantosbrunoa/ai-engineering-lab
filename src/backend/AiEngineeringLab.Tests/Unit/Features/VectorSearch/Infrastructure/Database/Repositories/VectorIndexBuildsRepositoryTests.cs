using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Repositories;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Infrastructure.Database.Repositories;

public sealed class VectorIndexBuildsRepositoryTests
{
    [Fact]
    public void CreateIndexSql_UsesFixedIdentifiersAndTheCosineOperators()
    {
        Assert.Equal(
            "CREATE INDEX vector_records_embedding_hnsw_idx ON vector_records USING hnsw (embedding_hnsw vector_cosine_ops) WITH (m = 16, ef_construction = 64)",
            VectorIndexBuildsRepository.CreateIndexSql("hnsw", 100));
        Assert.Equal(
            "CREATE INDEX vector_records_embedding_ivfflat_idx ON vector_records USING ivfflat (embedding_ivfflat vector_cosine_ops) WITH (lists = 4)",
            VectorIndexBuildsRepository.CreateIndexSql("ivfflat", 100));
        Assert.Equal(
            "CREATE INDEX vector_records_embedding_ivfflat_idx ON vector_records USING ivfflat (embedding_ivfflat vector_cosine_ops) WITH (lists = 10)",
            VectorIndexBuildsRepository.CreateIndexSql("ivfflat", 10000));
    }
}
