namespace AiEngineeringLab.Application.Errors;

/// <summary>A stable, machine-readable error. The frontend localizes it from Code and Parameters.</summary>
public sealed record LabError(string Code, string? Field = null, IReadOnlyDictionary<string, object>? Parameters = null);
