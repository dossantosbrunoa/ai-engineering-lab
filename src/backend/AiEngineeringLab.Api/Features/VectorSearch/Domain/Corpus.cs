namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>The validated corpus: its passages in file order and the identity of the snapshot they come from.</summary>
public sealed record Corpus(string Sha256, string Source, string Snapshot, string Revision, IReadOnlyList<CorpusPassage> Passages)
{
    // Stable values of the CORPUS_INVALID reason parameter.
    public const string InvalidManifest = "manifest";
    public const string InvalidChecksum = "checksum";
    public const string InvalidLine = "line";
    public const string DuplicatePassage = "duplicate";
    public const string InvalidLanguage = "language";
    public const string InvalidCount = "count";

    /// <summary>The passages that are not stored yet, in corpus order.</summary>
    public IReadOnlyList<CorpusPassage> MissingFrom(IReadOnlySet<string> storedSourceIds) =>
        [.. Passages.Where(passage => !storedSourceIds.Contains(passage.SourceId))];
}
