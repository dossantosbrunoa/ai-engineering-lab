namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>The validated example searches and the SHA-256 of the corpus they were judged for.</summary>
public sealed record ExampleSearchSet(string CorpusSha256, IReadOnlyList<ExampleSearch> Examples);
