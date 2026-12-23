namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>One judged example search: its exact text and the passages the project judged (unlisted ones are not relevant).</summary>
public sealed record ExampleSearch(string Id, string Text, string Language, string Category, IReadOnlyList<JudgedPassage> Judgments);
