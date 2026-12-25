using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.HybridSearch.Endpoints;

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
/// (the same check as the start of a loading, <c>StoredCollection.ComesFromAnotherCorpus</c>): it must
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
/// The state of the background loading (<c>SeedJob</c>), kept in memory only. <c>Committed</c> counts the
/// stored passages of the corpus. When the loading stops, <c>Running</c> becomes false and <c>Error</c> keeps the error
/// that stopped it, if any, until the next start.
/// </summary>
public sealed record SeedProgress(bool Running, int? Expected, int Committed, bool CancelRequested, LabError? Error)
{
    public static readonly SeedProgress Idle = new(false, null, 0, false, null);
}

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

public sealed record Evaluation(string ExampleId, IReadOnlyList<JudgedPassage> Judgments, IReadOnlyList<SearchMeasures> Measures);

/// <summary>The settings the learner cannot change, shown with each result.</summary>
public sealed record FixedSettings(double K1, double B, int Candidates, int RrfConstant);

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
