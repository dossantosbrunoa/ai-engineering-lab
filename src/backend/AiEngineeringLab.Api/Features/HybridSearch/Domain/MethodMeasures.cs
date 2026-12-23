namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>The measures of one method for a judged example. Recall and reciprocal rank are null when no passage is relevant.</summary>
public sealed record MethodMeasures(string Method, double Precision, double? Recall, double? ReciprocalRank);
