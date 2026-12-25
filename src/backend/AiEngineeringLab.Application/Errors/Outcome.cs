namespace AiEngineeringLab.Application.Errors;

/// <summary>What an operation returns: a value, or the stable errors that explain why there is none.</summary>
public sealed record Outcome<T>(T? Value, IReadOnlyList<LabError> Errors) where T : class
{
    /// <summary>The first error, for the operations that stop at the first problem; null when there is a value.</summary>
    public LabError? Error => Errors.Count > 0 ? Errors[0] : null;

    public static Outcome<T> Success(T value) => new(value, []);

    public static Outcome<T> Failure(IReadOnlyList<LabError> errors) => new(null, errors);

    public static Outcome<T> Failure(LabError error) => new(null, [error]);

    public static Outcome<T> Failure(string code, string? field = null, Dictionary<string, object>? parameters = null) =>
        Failure(new LabError(code, field, parameters));
}
