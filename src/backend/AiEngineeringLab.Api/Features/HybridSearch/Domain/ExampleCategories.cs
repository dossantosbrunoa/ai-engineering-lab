namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>The categories of the example searches, from the quotas in the lab specification.</summary>
public static class ExampleCategories
{
    public static readonly IReadOnlyList<string> All = ["exact", "other-words", "other-language", "name-and-other-words", "no-relevant"];
}
