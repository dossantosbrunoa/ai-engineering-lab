using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.VectorSearch.Endpoints;

// HTTP JSON contracts for POST /api/labs/vector-search/*. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record EmptyRequest;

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

/// <summary>
/// <c>SeedRecordsInTarget</c> counts the stored passages of the current corpus (same ID and same corpus SHA-256), or
/// every stored passage when no usable corpus is found. <c>StoredCorpusMismatch</c> is true when the corpus is usable
/// and some stored passages come from another corpus (another SHA-256): the collection must then be reset, which the
/// page says at once. Without a usable corpus there is nothing to compare with, so it is false.
/// </summary>
public sealed record StatusResponse(
    bool DatabaseReachable,
    bool DatabasePrepared,
    string? PgvectorVersion,
    CorpusStatus Corpus,
    int SeedRecords,
    int SeedRecordsInTarget,
    bool StoredCorpusMismatch,
    string Model,
    string EmbeddingProfile,
    string? StoredModelDigest,
    IReadOnlyList<IndexStatus> Indexes,
    SeedProgress Seed);

/// <summary>
/// The state of the background loading (<c>SeedJob</c>), kept in memory only. <c>Phase</c> is "embedding"
/// while passages are embedded and stored, "indexing" while the indexes are built, and null when nothing runs.
/// <c>TargetSize</c> is the number of passages being loaded: every passage of the corpus. <c>Committed</c> counts those
/// stored so far. When the loading stops, <c>Running</c>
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
