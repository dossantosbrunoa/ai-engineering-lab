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
    IReadOnlyList<IndexStatus> Indexes);

public sealed record SeedResponse(int Committed, int Inserted, int Remaining, int TargetSize);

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

    /// <summary>Only validated corpus sizes are offered (LAB-004: 100 in the first version).</summary>
    public static readonly IReadOnlyList<int> TargetSizes = [100];

    public static readonly IReadOnlyList<int> AllowedK = [5, 10, 20];

    public const int DefaultEfSearch = 40;
    public const int MaxEfSearch = 200;
    /// <summary>
    /// The fixed number of IVFFlat lists. pgvector's starting point (rows / 1000) gives 1 list for 100 records, which
    /// would check every vector; 4 lists let the effect of the lists searched be seen with few records.
    /// </summary>
    public const int IvfflatLists = 4;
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
