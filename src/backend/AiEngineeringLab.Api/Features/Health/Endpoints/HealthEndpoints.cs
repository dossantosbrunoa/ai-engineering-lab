namespace AiEngineeringLab.Api.Features.Health.Endpoints;

/// <summary>
/// Liveness check used by the frontend, Docker Compose and smoke tests.
/// It reports that the API process is running; it does not check external services.
/// </summary>
public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/health", () => TypedResults.Ok(new HealthResponse("ok")))
            .WithName("GetHealth");

        return endpoints;
    }
}

public sealed record HealthResponse(string Status);
