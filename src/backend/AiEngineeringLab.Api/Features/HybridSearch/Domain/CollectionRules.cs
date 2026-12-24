namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>What the stored collection accepts: which corpus it can belong to and which example searches fit it.</summary>
public static class CollectionRules
{
    /// <summary>
    /// True when the stored collection cannot belong to this corpus: its collection row or a stored passage has another
    /// corpus SHA-256, or passages are stored without the collection row (<paramref name="collectionCorpusSha256"/> is
    /// null). Such passages come from a loading this lab did not record (the row is written before the first batch), so
    /// their corpus cannot be trusted either. Used by the status, so the page can say it at once, and by the start of a
    /// loading, which refuses it (CORPUS_MISMATCH).
    /// </summary>
    public static bool ComesFromAnotherCorpus(
        string? collectionCorpusSha256, IReadOnlyCollection<string> passageCorpora, string corpusSha256) =>
        (collectionCorpusSha256 is not null && collectionCorpusSha256 != corpusSha256) ||
        passageCorpora.Any(sha => sha != corpusSha256) ||
        (collectionCorpusSha256 is null && passageCorpora.Count > 0);

    /// <summary>
    /// Checks the example searches against the stored collection: they must have been judged for the stored corpus, and every
    /// judged passage must be stored. Returns null when the examples can be used.
    /// </summary>
    public static string? CheckExamples(ExampleSearchSet set, string storedCorpusSha256, IReadOnlySet<string> storedSourceIds)
    {
        if (!string.Equals(set.CorpusSha256, storedCorpusSha256, StringComparison.OrdinalIgnoreCase)) return ExamplesUnavailableReasons.CorpusMismatch;
        return set.Examples.SelectMany(example => example.Judgments).All(judgment => storedSourceIds.Contains(judgment.SourceId))
            ? null
            : ExamplesUnavailableReasons.UnknownPassage;
    }
}
