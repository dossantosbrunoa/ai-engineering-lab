namespace AiEngineeringLab.Application.UseCases.Vectorization;

/// <summary>What the learner sent, not checked yet. <c>NgramSize</c> only applies to the N-grams strategy.</summary>
public sealed record VectorizationInput(IReadOnlyList<string?>? Documents, string? Strategy, int? NgramSize);
