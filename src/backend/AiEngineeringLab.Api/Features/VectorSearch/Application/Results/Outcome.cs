using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application.Results;

/// <summary>A result, or the stable error to send back.</summary>
public sealed record Outcome<T>(T? Value, LabError? Error) where T : class
{
    public static Outcome<T> Success(T value) => new(value, null);

    public static Outcome<T> Failure(string code, string? field = null, Dictionary<string, object>? parameters = null) =>
        new(null, new LabError(code, field, parameters));
}
