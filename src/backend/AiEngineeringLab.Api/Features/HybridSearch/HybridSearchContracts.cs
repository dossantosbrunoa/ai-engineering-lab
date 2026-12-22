using AiEngineeringLab.Api.Http;

namespace AiEngineeringLab.Api.Features.HybridSearch;

// HTTP JSON contracts for POST /api/labs/hybrid-search/*. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record EmptyRequest;

/// <summary>A search of the stored passages with the three methods. The text is never stored or logged.</summary>
public sealed record SearchRequest(string? Text, int? K);

public sealed record CorpusStatus(
    bool Available, string? ErrorCode, string? Reason, int Count, string? Sha256, string? Source, string? Snapshot, string? Revision);

/// <summary>The stored collection: the row written when a loading starts, and how many passages are stored.</summary>
public sealed record CollectionStatus(
    int? ExpectedCount, int StoredCount, string? CorpusSha256, string? ModelTag, string? ModelDigest, string? EmbeddingProfile);

/// <summary>An example search as the page lists it. Its judgments are sent only with a search of exactly its text.</summary>
public sealed record ExampleSummary(string Id, string Text, string Language, string Category);

/// <summary>
/// <c>StoredCorpusMismatch</c> is true when the corpus is usable and the stored collection comes from another corpus
/// (the same check as the start of a loading, <see cref="HybridCollection.ComesFromAnotherCorpusAsync"/>): it must
/// then be reset, which the page says at once. Without a usable corpus there is nothing to compare with, so it is false.
/// </summary>
public sealed record StatusResponse(
    bool DatabaseReachable,
    bool DatabasePrepared,
    CorpusStatus Corpus,
    CollectionStatus Collection,
    bool StoredCorpusMismatch,
    string Model,
    string EmbeddingProfile,
    SeedProgress Seed,
    IReadOnlyList<ExampleSummary> Examples,
    string? ExamplesUnavailable);

/// <summary>
/// The state of the background loading (<see cref="SeedJob"/>), kept in memory only. <c>Committed</c> counts the
/// stored passages of the corpus. When the loading stops, <c>Running</c> becomes false and <c>Error</c> keeps the error
/// that stopped it, if any, until the next start.
/// </summary>
public sealed record SeedProgress(bool Running, int? Expected, int Committed, bool CancelRequested, LabError? Error)
{
    public static readonly SeedProgress Idle = new(false, null, 0, false, null);
}

/// <summary>Where a stored passage came from: its Wikipedia article, revision and subject.</summary>
public sealed record PassageSource(
    string SourceId,
    string ArticleId,
    string Title,
    string SourceUrl,
    string Language,
    string Theme,
    int ParagraphIndex,
    string DatasetSource,
    string DatasetSnapshot,
    string DatasetRevision);

public sealed record LexicalResult(int Rank, long Id, string SourceId, PassageSource Source, string TextStart, double Score, IReadOnlyList<string> MatchedWords);

public sealed record VectorResult(int Rank, long Id, string SourceId, PassageSource Source, string TextStart, double Distance);

/// <summary>A passage of the combined list, with its position in each method's first 20 (null when it is not there).</summary>
public sealed record HybridResult(
    int Rank, long Id, string SourceId, PassageSource Source, string TextStart, double RrfScore, int? LexicalRank, int? VectorRank);

/// <summary>
/// The lexical list. <c>SearchWords</c> are the distinct words of the search text in the order of their first
/// occurrence; <c>NotInCollection</c> those that no stored passage contains.
/// </summary>
public sealed record LexicalSection(IReadOnlyList<string> SearchWords, IReadOnlyList<string> NotInCollection, IReadOnlyList<LexicalResult> Results);

public sealed record VectorSection(IReadOnlyList<VectorResult> Results);

public sealed record HybridSection(IReadOnlyList<HybridResult> Results);

/// <summary>Elapsed milliseconds of each step of one search: single observations, not a benchmark.</summary>
public sealed record SearchTimings(double Lexical, double Embedding, double Vector, double Fusion);

public sealed record FixedSettings(double K1, double B, int Candidates, int RrfConstant);

public sealed record JudgedPassage(string SourceId, int Grade);

/// <summary>The measures of one method for a judged example. Recall and reciprocal rank are null when no passage is relevant.</summary>
public sealed record MethodMeasures(string Method, double Precision, double? Recall, double? ReciprocalRank);

public sealed record Evaluation(string ExampleId, IReadOnlyList<JudgedPassage> Judgments, IReadOnlyList<MethodMeasures> Measures);

/// <summary>
/// The three lists of one search. The search text is not sent back: <c>SearchWords</c>, <c>MatchedWords</c> and
/// <c>NotInCollection</c> are derived from it. <c>Evaluation</c> is present only when the text equals a judged example.
/// </summary>
public sealed record SearchResponse(
    int K,
    int Passages,
    FixedSettings Settings,
    string QueryProfile,
    LexicalSection Lexical,
    VectorSection Vector,
    HybridSection Hybrid,
    SearchTimings Timings,
    Evaluation? Evaluation,
    string? ExamplesUnavailable);

public static class HybridSearchLimits
{
    /// <summary>The limit validated in LAB-003 for the same model, as in LAB-004.</summary>
    public const int MaxTextLength = 600;

    public const long MaxRequestBodyBytes = 32 * 1024;

    public static readonly IReadOnlyList<int> AllowedK = [5, 10];

    /// <summary>Each method's first passages that take part in the fusion.</summary>
    public const int Candidates = 20;

    /// <summary>The RRF constant; 60 is the value of Cormack, Clarke and Büttcher (2009) and of Azure AI Search.</summary>
    public const int RrfConstant = 60;

    /// <summary>BM25 settings: Apache Lucene's defaults, fixed in this lab.</summary>
    public const double K1 = 1.2;

    public const double B = 0.75;

    /// <summary>Characters of a stored passage sent with each result; the title links to the whole article.</summary>
    public const int TextStartLength = 300;

    public static readonly FixedSettings Settings = new(K1, B, Candidates, RrfConstant);
}

public static class SearchMethods
{
    public const string Lexical = "lexical";
    public const string Vector = "vector";
    public const string Hybrid = "hybrid";

    public static readonly IReadOnlyList<string> All = [Lexical, Vector, Hybrid];
}

/// <summary>Stable values of <c>examplesUnavailable</c>: why the example searches cannot be offered or measured.</summary>
public static class ExamplesUnavailableReasons
{
    public const string Missing = "missing";
    public const string Invalid = "invalid";
    public const string CorpusMismatch = "corpusMismatch";
    public const string UnknownPassage = "unknownPassage";
    public const string CollectionNotReady = "collectionNotReady";
}

public static class HybridSearchErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string InvalidText = "INVALID_TEXT";
    public const string KOutOfRange = "K_OUT_OF_RANGE";
    public const string DatabaseNotPrepared = "DATABASE_NOT_PREPARED";
    public const string CorpusMissing = "CORPUS_MISSING";
    public const string CorpusInvalid = "CORPUS_INVALID";
    public const string CorpusMismatch = "CORPUS_MISMATCH";
    public const string CollectionIncomplete = "COLLECTION_INCOMPLETE";
    public const string EmbeddingModelChanged = "EMBEDDING_MODEL_CHANGED";
    public const string OperationBusy = "OPERATION_BUSY";
    public const string DatabaseUnavailable = "DATABASE_UNAVAILABLE";
    public const string DatabaseTimeout = "DATABASE_TIMEOUT";
    public const string ServiceUnavailable = "EMBEDDING_SERVICE_UNAVAILABLE";
    public const string ModelNotAvailable = "EMBEDDING_MODEL_NOT_AVAILABLE";
    public const string Timeout = "EMBEDDING_TIMEOUT";
    public const string InvalidResponse = "INVALID_EMBEDDING_RESPONSE";
    public const string EmbeddingFailed = "EMBEDDING_FAILED";
    public const string Failed = "HYBRID_SEARCH_FAILED";
}
