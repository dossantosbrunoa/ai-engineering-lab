using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Application.UseCases.VectorSearch;
using AiEngineeringLab.Domain.Embeddings;
using AiEngineeringLab.Domain.VectorSearch;

namespace AiEngineeringLab.Api.Features.VectorSearch;

// HTTP JSON contracts for POST /api/labs/vector-search/*. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record EmptyRequest;

/// <summary>A search for the stored passages closest to the learner's text, which is never stored.</summary>
public sealed record SearchRequest(string? Text, int? K, IReadOnlyList<string>? Methods, int? EfSearch, int? Probes)
{
    public SearchInput ToInput() => new(Text, K, Methods, EfSearch, Probes);
}

public sealed record CorpusStatusResponse(
    bool Available,
    string? ErrorCode,
    string? Reason,
    int Count,
    string? Sha256,
    string? Source,
    string? Snapshot,
    string? Revision)
{
    public static CorpusStatusResponse From(CorpusLoadResult result) => new(
        result.Corpus is not null, result.ErrorCode, result.Reason, result.Corpus?.Passages.Count ?? 0,
        result.Corpus?.Sha256, result.Corpus?.Source, result.Corpus?.Snapshot, result.Corpus?.Revision);
}

public sealed record IndexStatusResponse(
    string Method,
    bool Ready,
    int? Lists,
    int? M,
    int? EfConstruction,
    long? SizeBytes,
    double? BuildMilliseconds,
    int? RecordCountAtBuild)
{
    public static IndexStatusResponse From(IndexStatus index) => new(
        index.Method, index.Ready, index.Lists, index.M, index.EfConstruction, index.SizeBytes, index.BuildMilliseconds, index.RecordCountAtBuild);
}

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
    CorpusStatusResponse Corpus,
    int SeedRecords,
    int SeedRecordsInTarget,
    bool StoredCorpusMismatch,
    string Model,
    string EmbeddingProfile,
    string? StoredModelDigest,
    IReadOnlyList<IndexStatusResponse> Indexes,
    SeedProgressResponse Seed)
{
    public static StatusResponse From(StatusResult result) => new(
        result.DatabaseReachable, result.DatabasePrepared, result.PgvectorVersion, CorpusStatusResponse.From(result.Corpus),
        result.SeedRecords, result.SeedRecordsInTarget, result.StoredCorpusMismatch, result.Model, EmbeddingFormats.DocumentProfile,
        result.StoredModelDigest, [.. result.Indexes.Select(IndexStatusResponse.From)], SeedProgressResponse.From(result.Seed));
}

/// <summary>The state of the background loading (<see cref="SeedProgress"/>).</summary>
public sealed record SeedProgressResponse(
    bool Running,
    int? TargetSize,
    int Committed,
    string? Phase,
    string? IndexBuilding,
    bool CancelRequested,
    LabError? Error)
{
    public static SeedProgressResponse From(SeedProgress progress) => new(
        progress.Running, progress.TargetSize, progress.Committed, progress.Phase, progress.IndexBuilding, progress.CancelRequested, progress.Error);
}

public sealed record SearchResultItem(int Rank, long Id, string Kind, string TextStart, RecordSource? Source, double Distance)
{
    /// <summary>The neighbors of a search, closest first, with their position from 1.</summary>
    public static IReadOnlyList<SearchResultItem> From(IEnumerable<Neighbor> neighbors) =>
        [.. neighbors.Select((item, index) => new SearchResultItem(index + 1, item.Id, item.Kind, item.TextStart, item.Source, item.Distance))];
}

/// <summary>
/// The outcome of one method. <c>MethodUsed</c> is read from the executed plan: "hnswIndex", "ivfflatIndex",
/// "sequentialScan" or "other". Recall is null for exact search and when the requested index was not used.
/// </summary>
public sealed record MethodResponse(
    string Method,
    string MethodUsed,
    bool PlanMatches,
    IReadOnlyList<SearchResultItem> Results,
    double MedianMilliseconds,
    IReadOnlyList<double> TimedRunsMilliseconds,
    double? Recall,
    IReadOnlyList<long> MissedExactIds,
    bool BoundaryTie,
    IReadOnlyDictionary<string, int> Settings)
{
    public static MethodResponse From(MethodResult result) => new(
        result.Run.Method, result.Run.MethodUsed, result.Run.PlanMatches, SearchResultItem.From(result.Run.Neighbors),
        result.Run.Median(), result.Run.TimedRunsMilliseconds, result.Recall, result.MissedExactIds, result.BoundaryTie, result.Settings);
}

/// <summary>
/// <c>ExactNeighbors</c> is the exact baseline used for recall (the first K, ordered by distance and then by ID), so the
/// page can show which neighbors an approximate method shared or missed even when exact search was not requested.
/// <c>QueryProfile</c> is the instruction the search text was embedded with; the text itself is not sent back.
/// </summary>
public sealed record SearchResponse(
    int K, int Records, string QueryProfile, IReadOnlyList<SearchResultItem> ExactNeighbors, IReadOnlyList<MethodResponse> Methods)
{
    public static SearchResponse From(SearchResult result) => new(
        result.K, result.Records, EmbeddingFormats.QueryProfile, SearchResultItem.From(result.ExactNeighbors),
        [.. result.Methods.Select(MethodResponse.From)]);
}
