using AiEngineeringLab.Api.Features.Chunking.Application;
using AiEngineeringLab.Api.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.Chunking.Endpoints;

public static class ChunkingEndpoints
{
    private const string InvalidRequestTitle = "Invalid chunking request";
    private const long MaxRequestBodyBytes = 1_048_576; // 1 MiB

    /// <summary>Registers the services of the chunking lab.</summary>
    public static IServiceCollection AddChunking(this IServiceCollection services)
    {
        services.AddScoped<ChunkingRunner>();
        return services;
    }

    public static IEndpointRouteBuilder MapChunkingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/labs/chunking/run", RunAsync).WithName("RunChunking");
        return endpoints;
    }

    private static async Task<IResult> RunAsync(
        HttpRequest httpRequest,
        IOptions<JsonOptions> jsonOptions,
        ChunkingRunner runner,
        CancellationToken cancellationToken)
    {
        var (request, problem) = await LabRequestReader.ReadAsync<ChunkingRequest>(
            httpRequest, jsonOptions, MaxRequestBodyBytes, InvalidRequestTitle, cancellationToken);
        if (request is null) return problem!;

        var outcome = runner.Run(request);

        return outcome.IsValid
            ? TypedResults.Ok(outcome.Response)
            : LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, outcome.Errors);
    }
}
