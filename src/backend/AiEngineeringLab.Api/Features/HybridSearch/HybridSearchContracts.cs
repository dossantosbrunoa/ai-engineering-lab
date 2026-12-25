using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Application.UseCases.HybridSearch;
using AiEngineeringLab.Domain.Embeddings;
using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Api.Features.HybridSearch;

// HTTP JSON contracts for POST /api/labs/hybrid-search/*. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record EmptyRequest;

/// <summary>A search of the stored passages with the three methods. The text is never stored or logged.</summary>
public sealed record SearchRequest(string? Text, int? K)
{
    public SearchInput ToInput() => new(Text, K);
}

public sealed record CorpusStatusResponse(
    bool Available, string? ErrorCode, string? Reason, int Count, string? Sha256, string? Source, string? Snapshot, string? Revision)
{
    public static CorpusStatusResponse From(CorpusLoadResult result) => new(
        result.Corpus is not null, result.ErrorCode, result.Reason, result.Corpus?.Passages.Count ?? 0,
        result.Corpus?.Sha256, result.Corpus?.Source, result.Corpus?.Snapshot, result.Corpus?.Revision);
}

/// <summary>The stored collection: the row written when a loading starts, and how many passages are stored.</summary>
public sealed record CollectionStatusResponse(
    int? ExpectedCount, int StoredCount, string? CorpusSha256, string? ModelTag, string? ModelDigest, string? EmbeddingProfile)
{
    /// <summary>Without a collection, because the database cannot be read, nothing is stored.</summary>
    public static CollectionStatusResponse From(StoredCollection? stored) => new(
        stored?.ExpectedCount, stored?.StoredCount ?? 0, stored?.CorpusSha256, stored?.ModelTag, stored?.ModelDigest, stored?.EmbeddingProfile);
}

/// <summary>An example search as the page lists it. Its judgments are sent only with a search of exactly its text.</summary>
public sealed record ExampleSummary(string Id, string Text, string Language, string Category)
{
    public static ExampleSummary From(ExampleSearch example) => new(example.Id, example.Text, example.Language, example.Category);
}

/// <summary>
/// <c>StoredCorpusMismatch</c> is true when the corpus is usable and the stored collection comes from another corpus
/// (the same check as the start of a loading, <c>StoredCollection.ComesFromAnotherCorpus</c>): it must
/// then be reset, which the page says at once. Without a usable corpus there is nothing to compare with, so it is false.
/// </summary>
public sealed record StatusResponse(
    bool DatabaseReachable,
    bool DatabasePrepared,
    CorpusStatusResponse Corpus,
    CollectionStatusResponse Collection,
    bool StoredCorpusMismatch,
    string Model,
    string EmbeddingProfile,
    SeedProgressResponse Seed,
    IReadOnlyList<ExampleSummary> Examples,
    string? ExamplesUnavailable)
{
    public static StatusResponse From(StatusResult result) => new(
        result.DatabaseReachable, result.DatabasePrepared, CorpusStatusResponse.From(result.Corpus), CollectionStatusResponse.From(result.Collection),
        result.StoredCorpusMismatch, result.Model, EmbeddingFormats.DocumentProfile, SeedProgressResponse.From(result.Seed),
        [.. result.Examples.Select(ExampleSummary.From)], result.ExamplesUnavailable);
}

/// <summary>The state of the background loading (<see cref="SeedProgress"/>).</summary>
public sealed record SeedProgressResponse(bool Running, int? Expected, int Committed, bool CancelRequested, LabError? Error)
{
    public static SeedProgressResponse From(SeedProgress progress) =>
        new(progress.Running, progress.Expected, progress.Committed, progress.CancelRequested, progress.Error);
}

public sealed record LexicalResult(int Rank, long Id, string SourceId, PassageSource Source, string TextStart, double Score, IReadOnlyList<string> MatchedWords)
{
    public static LexicalResult From(ScoredPassage item, int index)
    {
        var passage = item.Passage;
        return new(index + 1, passage.Id, passage.SourceId, passage.Source, passage.TextStart, item.Score, item.MatchedWords);
    }
}

public sealed record VectorResult(int Rank, long Id, string SourceId, PassageSource Source, string TextStart, double Distance)
{
    public static VectorResult From(NearestPassageResult item, int index)
    {
        var passage = item.Passage;
        return new(index + 1, passage.Id, passage.SourceId, passage.Source, passage.TextStart, item.Distance);
    }
}

/// <summary>A passage of the combined list, with its position in each method's first 20 (null when it is not there).</summary>
public sealed record HybridResult(
    int Rank, long Id, string SourceId, PassageSource Source, string TextStart, double RrfScore, int? LexicalRank, int? VectorRank)
{
    public static HybridResult From(HybridPassage item, int index)
    {
        var (passage, fusion) = item;
        return new(
            index + 1, passage.Id, passage.SourceId, passage.Source, passage.TextStart, fusion.Score, fusion.LexicalRank, fusion.VectorRank);
    }
}

/// <summary>
/// The lexical list. <c>SearchWords</c> are the distinct words of the search text in the order of their first
/// occurrence; <c>NotInCollection</c> those that no stored passage contains.
/// </summary>
public sealed record LexicalSection(IReadOnlyList<string> SearchWords, IReadOnlyList<string> NotInCollection, IReadOnlyList<LexicalResult> Results);

public sealed record VectorSection(IReadOnlyList<VectorResult> Results);

public sealed record HybridSection(IReadOnlyList<HybridResult> Results);

/// <summary>Elapsed milliseconds of each step of one search: single observations, not a benchmark.</summary>
public sealed record SearchTimingsResponse(double Lexical, double Embedding, double Vector, double Fusion)
{
    public static SearchTimingsResponse From(RetrievalTimings timings) => new(timings.Lexical, timings.Embedding, timings.Vector, timings.Fusion);
}

public sealed record EvaluationResponse(string ExampleId, IReadOnlyList<JudgedPassage> Judgments, IReadOnlyList<SearchMeasures> Measures)
{
    public static EvaluationResponse From(Evaluation evaluation) => new(evaluation.Example.Id, evaluation.Example.Judgments, evaluation.Measures);
}

/// <summary>The settings the learner cannot change, shown with each result.</summary>
public sealed record FixedSettings(double K1, double B, int Candidates, int RrfConstant)
{
    public static readonly FixedSettings OfTheLab = new(LexicalSearch.K1, LexicalSearch.B, ReciprocalRankFusion.Candidates, ReciprocalRankFusion.RrfConstant);
}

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
    SearchTimingsResponse Timings,
    EvaluationResponse? Evaluation,
    string? ExamplesUnavailable)
{
    public static SearchResponse From(SearchResult result) => new(
        result.K, result.Passages, FixedSettings.OfTheLab, EmbeddingFormats.QueryProfile,
        new LexicalSection(result.SearchWords, result.NotInCollection, [.. result.Lexical.Select(LexicalResult.From)]),
        new VectorSection([.. result.Vector.Select(VectorResult.From)]),
        new HybridSection([.. result.Hybrid.Select(HybridResult.From)]),
        SearchTimingsResponse.From(result.Timings),
        result.Evaluation is { } evaluation ? EvaluationResponse.From(evaluation) : null,
        result.ExamplesUnavailable);
}
