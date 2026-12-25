namespace AiEngineeringLab.Application.UseCases.VectorSearch;

/// <summary>
/// What the page needs to know before a search. <c>SeedRecordsInTarget</c> counts the stored passages of the current
/// corpus, or every stored passage when no usable corpus is found; <c>StoredCorpusMismatch</c> is true when some stored
/// passages come from another corpus.
/// </summary>
public sealed record StatusResult(
    bool DatabaseReachable,
    bool DatabasePrepared,
    string? PgvectorVersion,
    CorpusLoadResult Corpus,
    int SeedRecords,
    int SeedRecordsInTarget,
    bool StoredCorpusMismatch,
    string Model,
    string? StoredModelDigest,
    IReadOnlyList<IndexStatus> Indexes,
    SeedProgress Seed);
