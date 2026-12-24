namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>The validated corpus: its passages in file order and the identity of its source.</summary>
public sealed record Corpus(string Sha256, string Source, string Snapshot, string Revision, IReadOnlyList<CorpusPassage> Passages)
{
    /// <summary>The fewest passages a usable corpus has, so the vector list always fills its candidates.</summary>
    public const int MinimumPassages = ReciprocalRankFusion.Candidates;

    // Stable values of the CORPUS_INVALID reason parameter (LAB-004's).
    public const string InvalidManifest = "manifest";
    public const string InvalidChecksum = "checksum";
    public const string InvalidLine = "line";
    public const string DuplicatePassage = "duplicate";
    public const string InvalidLanguage = "language";
    public const string InvalidCount = "count";

    /// <summary>The ten subject names a passage can have (datasets/wikipedia/article_selection.json).</summary>
    public static readonly IReadOnlySet<string> Themes = new HashSet<string>(StringComparer.Ordinal)
    {
        "geography", "computer-science", "astronomy", "biology", "history", "energy", "physics", "chemistry", "mathematics", "engineering",
    };

    /// <summary>The passages that are not stored yet, in corpus order.</summary>
    public IReadOnlyList<CorpusPassage> MissingFrom(IReadOnlySet<string> storedSourceIds) =>
        [.. Passages.Where(passage => !storedSourceIds.Contains(passage.SourceId))];
}
