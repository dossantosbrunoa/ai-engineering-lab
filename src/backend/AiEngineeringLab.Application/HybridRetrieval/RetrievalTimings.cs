namespace AiEngineeringLab.Application.HybridRetrieval;

/// <summary>Elapsed milliseconds of each step of one search: single observations, not a benchmark.</summary>
public sealed record RetrievalTimings(double Lexical, double Embedding, double Vector, double Fusion);
