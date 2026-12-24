namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>One judged example search: its exact text and the passages the project judged (unlisted ones are not relevant).</summary>
public sealed record ExampleSearch(string Id, string Text, string Language, string Category, IReadOnlyList<JudgedPassage> Judgments)
{
    /// <summary>The categories an example can have, from the quotas in the lab specification.</summary>
    public static readonly IReadOnlyList<string> Categories = ["exact", "other-words", "other-language", "name-and-other-words", "no-relevant"];

    /// <summary>The source IDs of the passages judged directly relevant (grade 2). Grade 1 is shown but never counted.</summary>
    public IReadOnlySet<string> RelevantIds() =>
        Judgments.Where(judgment => judgment.Grade == 2).Select(judgment => judgment.SourceId).ToHashSet(StringComparer.Ordinal);

    /// <summary>The measures of the three methods for this example, from the source IDs each one listed, best first.</summary>
    public IReadOnlyList<SearchMeasures> Evaluate(
        int k, IReadOnlyList<string> lexical, IReadOnlyList<string> vector, IReadOnlyList<string> hybrid)
    {
        var relevant = RelevantIds();
        return
        [
            SearchMeasures.For(SearchMeasures.Lexical, lexical, relevant, k),
            SearchMeasures.For(SearchMeasures.Vector, vector, relevant, k),
            SearchMeasures.For(SearchMeasures.Hybrid, hybrid, relevant, k),
        ];
    }
}

/// <summary>A passage judged for an example search: grade 2 is directly relevant, grade 1 partially relevant.</summary>
public sealed record JudgedPassage(string SourceId, int Grade);
