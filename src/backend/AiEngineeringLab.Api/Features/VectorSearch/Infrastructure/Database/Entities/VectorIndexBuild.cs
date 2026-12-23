namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Entities;

/// <summary>The last successful build of one vector index, with the settings and measurements shown in the lab.</summary>
public sealed class VectorIndexBuild
{
    /// <summary>"hnsw" or "ivfflat".</summary>
    public required string Method { get; set; }

    public int? Lists { get; set; }
    public int? M { get; set; }
    public int? EfConstruction { get; set; }
    public int RecordCount { get; set; }
    public double BuildMilliseconds { get; set; }
    public DateTimeOffset BuiltAt { get; set; }
}
