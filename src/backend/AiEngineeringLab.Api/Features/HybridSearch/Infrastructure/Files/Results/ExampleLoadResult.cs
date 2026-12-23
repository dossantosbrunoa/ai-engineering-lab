using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files.Results;

/// <summary>The example searches, or the stable reason they cannot be used (<see cref="ExamplesUnavailableReasons"/>).</summary>
public sealed record ExampleLoadResult(ExampleSearchSet? Set, string? Unavailable);
