using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>The example searches, or the stable reason they cannot be used (<see cref="ExampleSearchSet"/>).</summary>
public sealed record ExampleLoadResult(ExampleSearchSet? Set, string? Unavailable);
