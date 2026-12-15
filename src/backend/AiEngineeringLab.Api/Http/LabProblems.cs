namespace AiEngineeringLab.Api.Http;

/// <summary>A stable, machine-readable error. The frontend localizes it from Code and Parameters.</summary>
public sealed record LabError(string Code, string? Field = null, IReadOnlyDictionary<string, object>? Parameters = null);

/// <summary>RFC 7807 problem details with a list of stable error codes.</summary>
public sealed record LabProblem(string Type, string Title, int Status, IReadOnlyList<LabError> Errors);

/// <summary>Builds the error responses of every lab endpoint. Each lab keeps its own titles and error codes.</summary>
public static class LabProblems
{
    /// <summary>The request cannot be read, has a value of the wrong type or is too large. Used by every lab.</summary>
    public const string InvalidRequestCode = "INVALID_REQUEST";

    // Placeholders until the project has a public URL.
    private const string ValidationType = "https://github.com/ai-engineering-lab/errors/validation";
    private const string ServerType = "https://github.com/ai-engineering-lab/errors/server";
    private const string UpstreamType = "https://github.com/ai-engineering-lab/errors/upstream";

    public static IResult Validation(int status, string title, IReadOnlyList<LabError> errors) =>
        Create(ValidationType, status, title, errors);

    /// <summary>
    /// A local service the lab depends on (for example Ollama) is unavailable, too slow or answered badly:
    /// 502, 503 or 504. Never include the service's own error text or the learner's text.
    /// </summary>
    public static IResult Upstream(int status, string title, LabError error) =>
        Create(UpstreamType, status, title, [error]);

    /// <summary>
    /// The request is valid but cannot run in the current state, for example before the database is prepared or
    /// while another operation runs (409).
    /// </summary>
    public static IResult Conflict(string title, LabError error) =>
        Create(ValidationType, StatusCodes.Status409Conflict, title, [error]);

    /// <summary>
    /// Work done by this process took longer than the lab's own time limit (504), for example LAB-007's calculation.
    /// Unlike <see cref="Upstream"/>, no other service is involved. The body carries a stable code, so the page shows
    /// the lab's message rather than a network error.
    /// </summary>
    public static IResult Timeout(string title, LabError error) =>
        Create(ServerType, StatusCodes.Status504GatewayTimeout, title, [error]);

    /// <summary>An unexpected failure. Never include exception details or the learner's text.</summary>
    public static IResult ServerError(string title, LabError error) =>
        Create(ServerType, StatusCodes.Status500InternalServerError, title, [error]);

    private static IResult Create(string type, int status, string title, IReadOnlyList<LabError> errors) =>
        Results.Json(
            new LabProblem(type, title, status, errors),
            statusCode: status,
            contentType: "application/problem+json");
}
