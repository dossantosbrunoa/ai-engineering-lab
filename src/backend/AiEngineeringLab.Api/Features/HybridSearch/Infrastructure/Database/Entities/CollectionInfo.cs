namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Entities;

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
