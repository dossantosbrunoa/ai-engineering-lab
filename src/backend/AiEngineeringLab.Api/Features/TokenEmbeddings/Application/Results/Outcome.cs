using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Application.Results;

/// <summary>The result of an operation: a value, or the stable errors that explain why there is none.</summary>
public sealed record Outcome<T>(T? Value, IReadOnlyList<LabError> Errors) where T : class
{
    public static Outcome<T> Ok(T value) => new(value, []);

    public static Outcome<T> Fail(params LabError[] errors) => new(null, errors);
}
