namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>The ten subject names a corpus passage can have (datasets/wikipedia/article_selection.json).</summary>
public static class CorpusThemes
{
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        "geography", "computer-science", "astronomy", "biology", "history", "energy", "physics", "chemistry", "mathematics", "engineering",
    };
}
