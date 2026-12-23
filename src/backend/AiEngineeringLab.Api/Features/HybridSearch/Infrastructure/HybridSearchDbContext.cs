using Microsoft.EntityFrameworkCore;
using Pgvector;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;

/// <summary>One stored corpus passage and its embedding, with everything needed to attribute it.</summary>
public sealed class Passage
{
    public long Id { get; set; }
    public required string SourceId { get; set; }
    public required string ArticleId { get; set; }
    public required string Title { get; set; }
    public required string SourceUrl { get; set; }
    public required string Language { get; set; }
    public required string Theme { get; set; }
    public int ParagraphIndex { get; set; }
    public required string DatasetSource { get; set; }
    public required string DatasetSnapshot { get; set; }

    /// <summary>The passage's own Wikipedia revision ID (decision of 2026-12-09).</summary>
    public required string DatasetRevision { get; set; }

    public required string CorpusSha256 { get; set; }
    public required string Content { get; set; }
    public required Vector Embedding { get; set; }
    public required string ModelTag { get; set; }
    public required string ModelDigest { get; set; }
    public required string EmbeddingProfile { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>
/// The stored collection, one row written when a loading starts. Search reads it, so it needs neither the corpus
/// files nor the manifest: a fully loaded collection stays searchable when the corpus files are gone.
/// </summary>
public sealed class CollectionInfo
{
    /// <summary>Always 1: the table has one row.</summary>
    public int Id { get; set; }

    public required string CorpusSha256 { get; set; }
    public int ExpectedCount { get; set; }
    public required string ModelTag { get; set; }
    public required string ModelDigest { get; set; }
    public required string EmbeddingProfile { get; set; }
}

/// <summary>
/// The lab's database: everything lives in the PostgreSQL schema hybrid_search, including the migration history
/// (set where the context is registered), so LAB-004's tables and history are never touched (ADR-008). Creating the
/// context does not connect. The vector search and the lexical read use raw SQL (see HybridSearchService).
/// </summary>
public sealed class HybridSearchDbContext(DbContextOptions<HybridSearchDbContext> options) : DbContext(options)
{
    /// <summary>Final: changing it after the first migration would make EF apply the initial migration again.</summary>
    public const string Schema = "hybrid_search";

    public const string MigrationsHistoryTable = "__EFMigrationsHistory";
    public const string PassagesTable = "passages";
    public const string CollectionTable = "collection";

    public DbSet<Passage> Passages => Set<Passage>();
    public DbSet<CollectionInfo> Collection => Set<CollectionInfo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        // CREATE EXTENSION IF NOT EXISTS: LAB-004 may have created it already; no Down method drops it.
        modelBuilder.HasPostgresExtension("vector");

        modelBuilder.Entity<Passage>(passage =>
        {
            passage.ToTable(PassagesTable);
            passage.HasKey(item => item.Id);
            passage.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            passage.Property(item => item.SourceId).HasColumnName("source_id");
            passage.Property(item => item.ArticleId).HasColumnName("article_id");
            passage.Property(item => item.Title).HasColumnName("title");
            passage.Property(item => item.SourceUrl).HasColumnName("source_url");
            passage.Property(item => item.Language).HasColumnName("language");
            passage.Property(item => item.Theme).HasColumnName("theme");
            passage.Property(item => item.ParagraphIndex).HasColumnName("paragraph_index");
            passage.Property(item => item.DatasetSource).HasColumnName("dataset_source");
            passage.Property(item => item.DatasetSnapshot).HasColumnName("dataset_snapshot");
            passage.Property(item => item.DatasetRevision).HasColumnName("dataset_revision");
            passage.Property(item => item.CorpusSha256).HasColumnName("corpus_sha256");
            passage.Property(item => item.Content).HasColumnName("content");
            passage.Property(item => item.Embedding).HasColumnName("embedding").HasColumnType("vector(768)");
            passage.Property(item => item.ModelTag).HasColumnName("model_tag");
            passage.Property(item => item.ModelDigest).HasColumnName("model_digest");
            passage.Property(item => item.EmbeddingProfile).HasColumnName("embedding_profile");
            passage.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            // A corpus passage is stored at most once, so a repeated or resumed loading never duplicates rows.
            passage.HasIndex(item => item.SourceId).IsUnique().HasDatabaseName("ux_passages_source_id");
        });

        modelBuilder.Entity<CollectionInfo>(collection =>
        {
            collection.ToTable(CollectionTable, table => table.HasCheckConstraint("ck_collection_single_row", "id = 1"));
            collection.HasKey(item => item.Id);
            collection.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
            collection.Property(item => item.CorpusSha256).HasColumnName("corpus_sha256");
            collection.Property(item => item.ExpectedCount).HasColumnName("expected_count");
            collection.Property(item => item.ModelTag).HasColumnName("model_tag");
            collection.Property(item => item.ModelDigest).HasColumnName("model_digest");
            collection.Property(item => item.EmbeddingProfile).HasColumnName("embedding_profile");
        });
    }
}
