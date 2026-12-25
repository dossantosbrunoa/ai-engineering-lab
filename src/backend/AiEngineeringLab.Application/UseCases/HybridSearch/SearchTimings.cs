namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>Elapsed milliseconds of each step of one search: single observations, not a benchmark.</summary>
public sealed record SearchTimings(double Lexical, double Embedding, double Vector, double Fusion);
