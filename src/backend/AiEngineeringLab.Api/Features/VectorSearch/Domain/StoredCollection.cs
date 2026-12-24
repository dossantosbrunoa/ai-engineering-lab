namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>
/// The stored records as a whole. <c>Count</c> includes every record and <c>SeedCount</c> only the sample passages;
/// <c>SeedCorpora</c> has the SHA-256 of every corpus those passages were loaded from; <c>ModelDigest</c> identifies the
/// model that produced the vectors, null when nothing is stored.
/// </summary>
public sealed record StoredCollection(int Count, int SeedCount, IReadOnlyCollection<string> SeedCorpora, string? ModelDigest)
{
    /// <summary>True when a stored sample passage was loaded from another corpus: the collection must then be reset.</summary>
    public bool ComesFromAnotherCorpus(string corpusSha256) => SeedCorpora.Any(sha => sha != corpusSha256);

    /// <summary>
    /// True when new embeddings can be compared with the stored ones: they come from the same version of the model, or
    /// nothing is stored yet. Vectors of different models are not in the same vector space.
    /// </summary>
    public bool AcceptsModel(string? digest) => ModelDigest is null || ModelDigest == digest;
}
