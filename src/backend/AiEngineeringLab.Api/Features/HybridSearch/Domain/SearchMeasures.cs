namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>
/// The three measures of one method for a judged example search (LAB-005 specification, Metrics). R is the set of
/// passages judged directly relevant (grade 2), in either language; T is the list of the method's first K results.
/// </summary>
public sealed record SearchMeasures(string Method, double Precision, double? Recall, double? ReciprocalRank)
{
    // The methods, as the page receives them.
    public const string Lexical = "lexical";
    public const string Vector = "vector";
    public const string Hybrid = "hybrid";

    /// <summary>Calculates the measures from the source IDs a method listed, best first.</summary>
    public static SearchMeasures For(string method, IReadOnlyList<string> results, IReadOnlySet<string> relevant, int k) =>
        new(method, PrecisionAt(k, results, relevant), RecallAt(k, results, relevant), ReciprocalRankAt(k, results, relevant));

    /// <summary>|T ∩ R| / K. Missing results count as not relevant, so a list shorter than K is not rewarded.</summary>
    public static double PrecisionAt(int k, IReadOnlyList<string> results, IReadOnlySet<string> relevant) =>
        (double)results.Take(k).Count(relevant.Contains) / k;

    /// <summary>|T ∩ R| / |R|, or null when no passage is relevant (the measure does not apply).</summary>
    public static double? RecallAt(int k, IReadOnlyList<string> results, IReadOnlySet<string> relevant) =>
        relevant.Count == 0 ? null : (double)results.Take(k).Count(relevant.Contains) / relevant.Count;

    /// <summary>1 / position of the first relevant passage among the first K, 0 if none, or null when R is empty.</summary>
    public static double? ReciprocalRankAt(int k, IReadOnlyList<string> results, IReadOnlySet<string> relevant)
    {
        if (relevant.Count == 0) return null;
        var position = results.Take(k).Select((id, index) => (id, index)).FirstOrDefault(pair => relevant.Contains(pair.id));
        return position.id is null ? 0 : 1.0 / (position.index + 1);
    }
}
