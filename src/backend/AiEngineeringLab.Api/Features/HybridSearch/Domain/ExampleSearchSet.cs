namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>The validated example searches and the SHA-256 of the corpus they were judged for.</summary>
public sealed record ExampleSearchSet(string CorpusSha256, IReadOnlyList<ExampleSearch> Examples)
{
    // Stable values of examplesUnavailable: why the example searches cannot be offered or measured.
    public const string Missing = "missing";
    public const string Invalid = "invalid";
    public const string CorpusMismatch = "corpusMismatch";
    public const string UnknownPassage = "unknownPassage";
    public const string CollectionNotReady = "collectionNotReady";

    /// <summary>
    /// Why the examples cannot be used with the stored collection, or null when they can: they must have been judged for
    /// the stored corpus, and every judged passage must be stored.
    /// </summary>
    public string? ProblemWith(string storedCorpusSha256, IReadOnlySet<string> storedSourceIds)
    {
        if (!string.Equals(CorpusSha256, storedCorpusSha256, StringComparison.OrdinalIgnoreCase)) return CorpusMismatch;
        return Examples.SelectMany(example => example.Judgments).All(judgment => storedSourceIds.Contains(judgment.SourceId))
            ? null
            : UnknownPassage;
    }
}
