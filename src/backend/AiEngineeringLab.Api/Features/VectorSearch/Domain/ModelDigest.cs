namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>The digest that identifies the exact version of the embedding model.</summary>
public static class ModelDigest
{
    /// <summary>
    /// True when new embeddings can be compared with the stored ones: they come from the same version of the model, or
    /// nothing is stored yet. Vectors of different models are not in the same vector space.
    /// </summary>
    public static bool Matches(string? stored, string? current) => stored is null || stored == current;
}
