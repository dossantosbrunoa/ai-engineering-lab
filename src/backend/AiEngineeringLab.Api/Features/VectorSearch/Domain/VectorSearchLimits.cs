namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

public static class VectorSearchLimits
{
    /// <summary>The limit validated in LAB-003 for the same model; it keeps the search text inside the model's input limit.</summary>
    public const int MaxTextLength = 600;

    public const long MaxRequestBodyBytes = 32 * 1024;

    public static readonly IReadOnlyList<int> AllowedK = [5, 10, 20];

    public const int DefaultEfSearch = 40;
    public const int MaxEfSearch = 200;
    /// <summary>
    /// The number of IVFFlat lists for a collection of this many records. pgvector's and Microsoft Learn's starting
    /// point is rows / 1000. For the 573 passages of the shared Wikipedia corpus it would give no list at all (at
    /// least one is needed), and a single list checks every vector, so the lab uses at least 4, to let the effect of
    /// the lists searched be seen with few records. This minimum is a project choice, not a pgvector recommendation.
    /// </summary>
    public static int IvfflatListsFor(int records) => Math.Max(MinIvfflatLists, records / 1000);

    public const int MinIvfflatLists = 4;

    /// <summary>
    /// A first bound of "lists searched", checked before the index is read. The search then checks the lists of the
    /// actual index (4 for the shared corpus) and reports that as the maximum.
    /// </summary>
    public const int MaxIvfflatLists = 100;
    public const int DefaultProbes = 1;

    /// <summary>Fixed HNSW build settings (pgvector's defaults), shown as index information.</summary>
    public const int HnswM = 16;
    public const int HnswEfConstruction = 64;

    /// <summary>Characters of a stored passage shown with each result; the title links to the whole article.</summary>
    public const int TextStartLength = 300;

    /// <summary>Each method runs once untimed, then this many timed runs; the median is reported.</summary>
    public const int TimedRuns = 5;
}
