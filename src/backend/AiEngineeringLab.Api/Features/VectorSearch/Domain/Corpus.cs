namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>The validated corpus: its records in manifest order and the identity of the snapshot they come from.</summary>
public sealed record Corpus(string Sha256, string Source, string Snapshot, string Revision, IReadOnlyList<CorpusRecord> Records);
