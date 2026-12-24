namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>
/// One vector index: its method, the number of records it is built from and its build settings. <c>Lists</c> applies only
/// to IVFFlat; <c>M</c> and <c>EfConstruction</c> only to HNSW.
/// </summary>
public sealed record VectorIndex(string Method, int RecordCount, int? Lists, int? M, int? EfConstruction)
{
    /// <summary>Fixed HNSW build settings (pgvector's defaults), shown as index information.</summary>
    public const int HnswM = 16;

    public const int HnswEfConstruction = 64;

    public const int MinIvfflatLists = 4;

    /// <summary>The index the lab builds with this method for a collection of this many records.</summary>
    public static VectorIndex For(string method, int records) => method switch
    {
        VectorSearchMethods.Hnsw => new(method, records, null, HnswM, HnswEfConstruction),
        VectorSearchMethods.IvfFlat => new(method, records, IvfflatListsFor(records), null, null),
        _ => throw new ArgumentOutOfRangeException(nameof(method)),
    };

    /// <summary>
    /// The number of IVFFlat lists for a collection of this many records. pgvector's and Microsoft Learn's starting
    /// point is rows / 1000. For the 573 passages of the shared Wikipedia corpus it would give no list at all (at
    /// least one is needed), and a single list checks every vector, so the lab uses at least 4, to let the effect of
    /// the lists searched be seen with few records. This minimum is a project choice, not a pgvector recommendation.
    /// </summary>
    public static int IvfflatListsFor(int records) => Math.Max(MinIvfflatLists, records / 1000);

    /// <summary>True when it is the index the lab would build for the records stored now; otherwise it is rebuilt.</summary>
    public bool IsCurrent(int records) => this == For(Method, records);
}
