using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>The judged example that has exactly the text of the search, and the measures of the three methods for it.</summary>
public sealed record Evaluation(ExampleSearch Example, IReadOnlyList<SearchMeasures> Measures);
