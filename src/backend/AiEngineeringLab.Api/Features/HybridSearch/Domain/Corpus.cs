namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>The validated corpus: its records in file order and the identity of its source.</summary>
public sealed record Corpus(string Sha256, string Source, string Snapshot, string Revision, IReadOnlyList<CorpusRecord> Records);
