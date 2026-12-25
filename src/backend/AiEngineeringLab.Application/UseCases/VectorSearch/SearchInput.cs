namespace AiEngineeringLab.Application.UseCases.VectorSearch;

/// <summary>A search for the stored passages closest to the learner's text, which is never stored.</summary>
public sealed record SearchInput(string? Text, int? K, IReadOnlyList<string>? Methods, int? EfSearch, int? Probes);
