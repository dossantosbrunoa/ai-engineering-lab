using AiEngineeringLab.Api.Http;

namespace AiEngineeringLab.Api.Features.VectorDatabase;

// HTTP JSON contracts for POST /api/labs/vector-database/*. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record EmptyRequest;

public sealed record SeedRequest(int? TargetSize);

/// <summary>A search for the stored passages closest to the learner's text, which is never stored.</summary>
public sealed record SearchRequest(string? Text, int? K, IReadOnlyList<string>? Methods, int? EfSearch, int? Probes);

public sealed record CorpusStatus(
    bool Available,
    string? ErrorCode,
    string? Reason,
    int Count,
    string? Sha256,
    string? Source,
    string? Snapshot,
    string? Revision);

public sealed record IndexStatus(
    string Method,
    bool Ready,
    int? Lists,
    int? M,
    int? EfConstruction,
    long? SizeBytes,
    double? BuildMilliseconds,
    int? RecordCountAtBuild);

public sealed record StatusResponse(
    bool DatabaseReachable,
    bool DatabasePrepared,
    string? PgvectorVersion,
    CorpusStatus Corpus,
    IReadOnlyList<int> TargetSizes,
    int SeedRecords,
    int SeedRecordsInTarget,
    string Model,
    string EmbeddingProfile,
    string? StoredModelDigest,
    IReadOnlyList<IndexStatus> Indexes,
    SeedProgress Seed);

/// <summary>
/// The state of the background loading (<see cref="SeedJob"/>), kept in memory only. <c>Phase</c> is "embedding"
/// while passages are embedded and stored, "indexing" while the indexes are built, and null when nothing runs.
/// <c>Committed</c> counts the passages of <c>TargetSize</c> stored so far. When the loading stops, <c>Running</c>
/// becomes false and <c>Error</c> keeps the error that stopped it, if any, until the next start. A restarted API
/// starts with nothing running; the stored passages stay, and starting again continues from them.
/// </summary>
public sealed record SeedProgress(
    bool Running,
    int? TargetSize,
    int Committed,
    string? Phase,
    string? IndexBuilding,
    bool CancelRequested,
    LabError? Error)
{
    public static readonly SeedProgress Idle = new(false, null, 0, null, null, false, null);
}

public static class SeedPhases
{
    public const string Embedding = "embedding";
    public const string Indexing = "indexing";
}

/// <summary>Where a stored passage came from: its Wikipedia article and the dataset snapshot.</summary>
public sealed record RecordSource(
    string SourceId,
    string ArticleId,
    string Title,
    string SourceUrl,
    string Language,
    string DatasetSource,
    string DatasetSnapshot,
    string DatasetRevision);

public sealed record SearchResultItem(int Rank, long Id, string Kind, string TextStart, RecordSource? Source, double Distance);

/// <summary>
/// The outcome of one method. <c>MethodUsed</c> is read from the executed plan: "hnswIndex", "ivfflatIndex",
/// "sequentialScan" or "other". Recall is null for exact search and when the requested index was not used.
/// </summary>
public sealed record MethodResult(
    string Method,
    string MethodUsed,
    bool PlanMatches,
    IReadOnlyList<SearchResultItem> Results,
    double MedianMilliseconds,
    IReadOnlyList<double> TimedRunsMilliseconds,
    double? Recall,
    IReadOnlyList<long> MissedExactIds,
    bool BoundaryTie,
    IReadOnlyDictionary<string, int> Settings);

/// <summary>
/// <c>ExactNeighbors</c> is the exact baseline used for recall (the first K, ordered by distance and then by ID), so the
/// page can show which neighbors an approximate method shared or missed even when exact search was not requested.
/// <c>QueryProfile</c> is the instruction the search text was embedded with; the text itself is not sent back.
/// </summary>
public sealed record SearchResponse(
    int K, int Records, string QueryProfile, IReadOnlyList<SearchResultItem> ExactNeighbors, IReadOnlyList<MethodResult> Methods);

public static class VectorDatabaseLimits
{
    /// <summary>The limit validated in LAB-003 for the same model; it keeps the search text inside the model's input limit.</summary>
    public const int MaxTextLength = 600;

    public const long MaxRequestBodyBytes = 32 * 1024;

    /// <summary>
    /// The collection sizes offered, each the first N passages of the corpus (so 100 can grow to 10,000). A size is
    /// offered only when the corpus has that many passages.
    /// </summary>
    public static readonly IReadOnlyList<int> TargetSizes = [100, 10000];

    public static readonly IReadOnlyList<int> AllowedK = [5, 10, 20];

    public const int DefaultEfSearch = 40;
    public const int MaxEfSearch = 200;
    /// <summary>
    /// The number of IVFFlat lists for a collection of this many records. pgvector's and Microsoft Learn's starting
    /// point is rows / 1000: 10 lists for 10,000 records. For 100 records it would give 1 list, which checks every
    /// vector, so the lab uses 4 there, to let the effect of the lists searched be seen with few records.
    /// </summary>
    public static int IvfflatListsFor(int records) => Math.Max(MinIvfflatLists, records / 1000);

    public const int MinIvfflatLists = 4;

    /// <summary>The most lists any offered size gets: the upper bound of "lists searched" before the index is read.</summary>
    public static int MaxIvfflatLists => IvfflatListsFor(TargetSizes.Max());
    public const int DefaultProbes = 1;

    /// <summary>Fixed HNSW build settings (pgvector's defaults), shown as index information.</summary>
    public const int HnswM = 16;
    public const int HnswEfConstruction = 64;

    /// <summary>Characters of a stored passage shown with each result; the title links to the whole article.</summary>
    public const int TextStartLength = 300;

    /// <summary>Each method runs once untimed, then this many timed runs; the median is reported.</summary>
    public const int TimedRuns = 5;
}

public static class VectorDatabaseMethods
{
    public const string Exact = "exact";
    public const string Hnsw = "hnsw";
    public const string IvfFlat = "ivfflat";

    public static readonly IReadOnlyList<string> All = [Exact, Hnsw, IvfFlat];
    public static readonly IReadOnlyList<string> Indexed = [Hnsw, IvfFlat];
}

public static class VectorDatabaseErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string InvalidText = "INVALID_TEXT";
    public const string KOutOfRange = "K_OUT_OF_RANGE";
    public const string SearchEffortOutOfRange = "SEARCH_EFFORT_OUT_OF_RANGE";
    public const string ProbesOutOfRange = "PROBES_OUT_OF_RANGE";
    public const string InvalidMethod = "INVALID_METHOD";
    public const string InvalidTargetSize = "INVALID_TARGET_SIZE";
    public const string DatabaseNotPrepared = "DATABASE_NOT_PREPARED";
    public const string CorpusMissing = "CORPUS_MISSING";
    public const string CorpusInvalid = "CORPUS_INVALID";
    public const string CorpusMismatch = "CORPUS_MISMATCH";
    public const string EmbeddingModelChanged = "EMBEDDING_MODEL_CHANGED";
    public const string IndexNotReady = "INDEX_NOT_READY";
    public const string NotEnoughRecords = "NOT_ENOUGH_RECORDS";
    public const string OperationBusy = "OPERATION_BUSY";
    public const string DatabaseUnavailable = "DATABASE_UNAVAILABLE";
    public const string DatabaseTimeout = "DATABASE_TIMEOUT";
    public const string ServiceUnavailable = "EMBEDDING_SERVICE_UNAVAILABLE";
    public const string ModelNotAvailable = "EMBEDDING_MODEL_NOT_AVAILABLE";
    public const string Timeout = "EMBEDDING_TIMEOUT";
    public const string InvalidResponse = "INVALID_EMBEDDING_RESPONSE";
    public const string EmbeddingFailed = "EMBEDDING_FAILED";
    public const string Failed = "VECTOR_DATABASE_FAILED";
}
