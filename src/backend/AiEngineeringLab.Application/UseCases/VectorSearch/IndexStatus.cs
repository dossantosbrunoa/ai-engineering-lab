namespace AiEngineeringLab.Application.UseCases.VectorSearch;

/// <summary>One vector index: whether it can be searched and, only then, its settings and the measurements of its build.</summary>
public sealed record IndexStatus(
    string Method,
    bool Ready,
    int? Lists,
    int? M,
    int? EfConstruction,
    long? SizeBytes,
    double? BuildMilliseconds,
    int? RecordCountAtBuild);
