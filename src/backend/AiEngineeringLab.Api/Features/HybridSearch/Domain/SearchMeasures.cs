namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>
/// The three measures of a judged example search (LAB-005 specification, Metrics). R is the set of passages judged
/// directly relevant (grade 2), in either language; T is the list of a method's first K results. Passages judged
/// partially relevant (grade 1) are marked in the page but never counted.
/// </summary>
public static class SearchMeasures
{
    /// <summary>R: the source IDs of the passages judged directly relevant (grade 2).</summary>
    public static IReadOnlySet<string> Relevant(IEnumerable<JudgedPassage> judgments) =>
        judgments.Where(judgment => judgment.Grade == 2).Select(judgment => judgment.SourceId).ToHashSet(StringComparer.Ordinal);

    /// <summary>|T ∩ R| / K. Missing results count as not relevant, so a list shorter than K is not rewarded.</summary>
    public static double Precision(IReadOnlyList<string> results, IReadOnlySet<string> relevant, int k) =>
        (double)results.Take(k).Count(relevant.Contains) / k;

    /// <summary>|T ∩ R| / |R|, or null when no passage is relevant (the measure does not apply).</summary>
    public static double? Recall(IReadOnlyList<string> results, IReadOnlySet<string> relevant, int k) =>
        relevant.Count == 0 ? null : (double)results.Take(k).Count(relevant.Contains) / relevant.Count;

    /// <summary>1 / position of the first relevant passage among the first K, 0 if none, or null when R is empty.</summary>
    public static double? ReciprocalRank(IReadOnlyList<string> results, IReadOnlySet<string> relevant, int k)
    {
        if (relevant.Count == 0) return null;
        var position = results.Take(k).Select((id, index) => (id, index)).FirstOrDefault(pair => relevant.Contains(pair.id));
        return position.id is null ? 0 : 1.0 / (position.index + 1);
    }

    public static MethodMeasures For(string method, IReadOnlyList<string> results, IReadOnlySet<string> relevant, int k) =>
        new(method, Precision(results, relevant, k), Recall(results, relevant, k), ReciprocalRank(results, relevant, k));
}
