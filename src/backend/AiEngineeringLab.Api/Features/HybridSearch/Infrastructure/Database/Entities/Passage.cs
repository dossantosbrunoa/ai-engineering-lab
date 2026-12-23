using Pgvector;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Entities;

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
