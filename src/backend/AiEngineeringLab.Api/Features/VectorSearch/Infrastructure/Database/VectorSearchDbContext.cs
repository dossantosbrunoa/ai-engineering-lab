using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;

/// <summary>
/// The lab's database. EF Core migrations create the vector extension, the tables and their constraints (ADR-008).
/// Vector search, index builds and plans use raw SQL (see VectorIndexBuildsRepository and VectorRecordsRepository). Creating
/// the context does not connect: nothing touches the database until a LAB-004 request needs it.
/// </summary>
public sealed class VectorSearchDbContext(DbContextOptions<VectorSearchDbContext> options) : DbContext(options)
{
    public const string RecordsTable = "vector_records";
    public const string HnswColumn = "embedding_hnsw";
    public const string IvfflatColumn = "embedding_ivfflat";
    public const string HnswIndex = "vector_records_embedding_hnsw_idx";
    public const string IvfflatIndex = "vector_records_embedding_ivfflat_idx";

    public DbSet<VectorRecord> Records => Set<VectorRecord>();
    public DbSet<VectorIndexBuild> IndexBuilds => Set<VectorIndexBuild>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");

        modelBuilder.Entity<VectorRecord>(record =>
        {
            record.ToTable(RecordsTable, table =>
            {
                table.HasCheckConstraint("ck_vector_records_kind", "kind IN ('seed', 'user')");
                // Both columns hold the same vector; pgvector supports equality on vector (verified before implementation).
                table.HasCheckConstraint("ck_vector_records_same_embedding", $"{HnswColumn} = {IvfflatColumn}");
            });
            record.HasKey(item => item.Id);
            record.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            record.Property(item => item.Kind).HasColumnName("kind");
            record.Property(item => item.SourceId).HasColumnName("source_id");
            record.Property(item => item.ArticleId).HasColumnName("article_id");
            record.Property(item => item.Title).HasColumnName("title");
            record.Property(item => item.SourceUrl).HasColumnName("source_url");
            record.Property(item => item.Language).HasColumnName("language");
            record.Property(item => item.DatasetSource).HasColumnName("dataset_source");
            record.Property(item => item.DatasetSnapshot).HasColumnName("dataset_snapshot");
            record.Property(item => item.DatasetRevision).HasColumnName("dataset_revision");
            record.Property(item => item.CorpusSha256).HasColumnName("corpus_sha256");
            record.Property(item => item.Content).HasColumnName("content");
            record.Property(item => item.EmbeddingHnsw).HasColumnName(HnswColumn).HasColumnType("vector(768)");
            record.Property(item => item.EmbeddingIvfflat).HasColumnName(IvfflatColumn).HasColumnType("vector(768)");
            record.Property(item => item.ModelTag).HasColumnName("model_tag");
            record.Property(item => item.ModelDigest).HasColumnName("model_digest");
            record.Property(item => item.EmbeddingProfile).HasColumnName("embedding_profile");
            record.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            // A corpus passage is stored at most once; learner records have no source ID (NULLs are distinct).
            record.HasIndex(item => item.SourceId).IsUnique().HasDatabaseName("ux_vector_records_source_id");
        });

        modelBuilder.Entity<VectorIndexBuild>(build =>
        {
            build.ToTable("vector_index_builds", table =>
                table.HasCheckConstraint("ck_vector_index_builds_method", "method IN ('hnsw', 'ivfflat')"));
            build.HasKey(item => item.Method);
            build.Property(item => item.Method).HasColumnName("method");
            build.Property(item => item.Lists).HasColumnName("lists");
            build.Property(item => item.M).HasColumnName("m");
            build.Property(item => item.EfConstruction).HasColumnName("ef_construction");
            build.Property(item => item.RecordCount).HasColumnName("record_count");
            build.Property(item => item.BuildMilliseconds).HasColumnName("build_milliseconds");
            build.Property(item => item.BuiltAt).HasColumnName("built_at");
        });
    }
}
