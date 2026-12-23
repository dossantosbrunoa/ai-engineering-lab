namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

public static class SearchMethods
{
    public const string Lexical = "lexical";
    public const string Vector = "vector";
    public const string Hybrid = "hybrid";

    public static readonly IReadOnlyList<string> All = [Lexical, Vector, Hybrid];
}
