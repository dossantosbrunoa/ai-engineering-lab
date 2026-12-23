namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

public static class VectorSearchMethods
{
    public const string Exact = "exact";
    public const string Hnsw = "hnsw";
    public const string IvfFlat = "ivfflat";

    public static readonly IReadOnlyList<string> All = [Exact, Hnsw, IvfFlat];
    public static readonly IReadOnlyList<string> Indexed = [Hnsw, IvfFlat];
}
