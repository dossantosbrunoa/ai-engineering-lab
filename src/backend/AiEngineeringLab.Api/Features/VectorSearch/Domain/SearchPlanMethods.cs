namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>How PostgreSQL can execute a search, and which way counts for each search method.</summary>
public static class SearchPlanMethods
{
    public const string HnswIndex = "hnswIndex";
    public const string IvfflatIndex = "ivfflatIndex";

    /// <summary>Every row was checked.</summary>
    public const string SequentialScan = "sequentialScan";

    public const string Other = "other";

    /// <summary>What a plan must show for a search to count as that method.</summary>
    public static string Expected(string method) => method switch
    {
        VectorSearchMethods.Hnsw => HnswIndex,
        VectorSearchMethods.IvfFlat => IvfflatIndex,
        _ => SequentialScan,
    };
}
