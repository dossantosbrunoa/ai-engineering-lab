namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>A search of the stored passages with the three methods. The text is never stored or logged.</summary>
public sealed record SearchInput(string? Text, int? K);
