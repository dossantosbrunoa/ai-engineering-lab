using AiEngineeringLab.Api.Features.Chunking.Application;
using AiEngineeringLab.Api.Features.Chunking.Domain;
using AiEngineeringLab.Api.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.Chunking.Endpoints;

public static class ChunkingEndpoints
{
    private const string InvalidRequestTitle = "Invalid chunking request";

    public static IEndpointRouteBuilder MapChunkingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/labs/chunking/run", RunAsync).WithName("RunChunking");
        return endpoints;
    }

    private static async Task<IResult> RunAsync(
        HttpRequest httpRequest,
        IOptions<JsonOptions> jsonOptions,
        CancellationToken cancellationToken)
    {
        var (request, problem) = await LabRequestReader.ReadAsync<ChunkingRequest>(
            httpRequest, jsonOptions, ChunkingLimits.MaxRequestBodyBytes, InvalidRequestTitle, cancellationToken);
        if (request is null) return problem!;

        var outcome = ChunkingRunner.Run(request);

        return outcome.IsValid
            ? TypedResults.Ok(outcome.Response)
            : LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, outcome.Errors);
    }
}
