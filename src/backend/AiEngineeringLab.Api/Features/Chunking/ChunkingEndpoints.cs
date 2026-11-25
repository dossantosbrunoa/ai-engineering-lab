using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.Chunking;

public static class ChunkingEndpoints
{
    // Placeholder until the project has a public URL.
    private const string ProblemType = "https://github.com/ai-engineering-lab/errors/validation";

    public static IEndpointRouteBuilder MapChunkingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/labs/chunking/run", RunAsync).WithName("RunChunking");
        return endpoints;
    }

    // The body is read manually so malformed JSON and oversized bodies return the same
    // stable error contract as validation errors, instead of an empty framework 400.
    private static async Task<IResult> RunAsync(
        HttpRequest httpRequest,
        IOptions<JsonOptions> jsonOptions,
        CancellationToken cancellationToken)
    {
        if (httpRequest.ContentLength > ChunkingLimits.MaxRequestBodyBytes)
        {
            return Problem(StatusCodes.Status413PayloadTooLarge, "Request body too large", InvalidRequest());
        }

        var bodySizeFeature = httpRequest.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (bodySizeFeature is { IsReadOnly: false })
        {
            bodySizeFeature.MaxRequestBodySize = ChunkingLimits.MaxRequestBodyBytes;
        }

        ChunkingRequest? request;
        try
        {
            request = await JsonSerializer.DeserializeAsync<ChunkingRequest>(
                httpRequest.Body, jsonOptions.Value.SerializerOptions, cancellationToken);
        }
        catch (JsonException)
        {
            return Problem(StatusCodes.Status400BadRequest, "Invalid chunking request", InvalidRequest());
        }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Problem(StatusCodes.Status413PayloadTooLarge, "Request body too large", InvalidRequest());
        }

        if (request is null)
        {
            return Problem(StatusCodes.Status400BadRequest, "Invalid chunking request", InvalidRequest());
        }

        var outcome = ChunkingRunner.Run(request);

        return outcome.IsValid
            ? TypedResults.Ok(outcome.Response)
            : Problem(StatusCodes.Status400BadRequest, "Invalid chunking request", [.. outcome.Errors]);
    }

    private static ChunkingError InvalidRequest() => new(ChunkingErrorCodes.InvalidRequest);

    private static IResult Problem(int status, string title, params ChunkingError[] errors) =>
        Results.Json(
            new ChunkingProblem(ProblemType, title, status, errors),
            statusCode: status,
            contentType: "application/problem+json");
}
