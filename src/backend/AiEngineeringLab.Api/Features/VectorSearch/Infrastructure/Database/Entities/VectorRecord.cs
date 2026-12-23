using Pgvector;

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Entities;

/// <summary>
/// One stored text and its embedding. The same vector is written to two columns, one per index type, so the two
/// indexes can be compared separately: a teaching choice, not a production pattern (LAB-004 specification).
/// </summary>
public sealed class VectorRecord
{
    public const string SeedKind = "seed";

    public long Id { get; set; }

    /// <summary>"seed" for corpus passages, "user" for learner texts.</summary>
    public required string Kind { get; set; }

    // Where a seed record came from (all null for learner records). Kept for attribution (LAB-004, Scope).
    public string? SourceId { get; set; }
    public string? ArticleId { get; set; }
    public string? Title { get; set; }
    public string? SourceUrl { get; set; }
    public string? Language { get; set; }
    public string? DatasetSource { get; set; }
    public string? DatasetSnapshot { get; set; }
    public string? DatasetRevision { get; set; }
    public string? CorpusSha256 { get; set; }

    public required string Content { get; set; }

    public required Vector EmbeddingHnsw { get; set; }
    public required Vector EmbeddingIvfflat { get; set; }

    public required string ModelTag { get; set; }
    public required string ModelDigest { get; set; }
    public required string EmbeddingProfile { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
