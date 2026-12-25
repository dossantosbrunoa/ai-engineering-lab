using AiEngineeringLab.Api.Http;
using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Application.UseCases.Vectorization;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.Vectorization;

public static class VectorizationEndpoints
{
    private const string InvalidRequestTitle = "Invalid vectorization request";
    private const long MaxRequestBodyBytes = 1_048_576; // 1 MiB, the same transport limit as the other labs.

    /// <summary>Registers the services of the vectorization lab.</summary>
    public static IServiceCollection AddVectorization(this IServiceCollection services)
    {
        services.AddScoped<VectorizationUseCase>();
        return services;
    }

    public static IEndpointRouteBuilder MapVectorizationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/labs/vectorization/run", RunAsync).WithName("RunVectorization");
        return endpoints;
    }

    private static async Task<IResult> RunAsync(
        HttpRequest httpRequest,
        IOptions<JsonOptions> jsonOptions,
        VectorizationUseCase useCase,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var (request, problem) = await LabRequestReader.ReadAsync<VectorizationRequest>(
            httpRequest, jsonOptions, MaxRequestBodyBytes, InvalidRequestTitle, cancellationToken);
        if (request is null) return problem!;

        Outcome<VectorizationResult> outcome;
        try
        {
            outcome = useCase.Run(request.ToInput());
        }
        catch (Exception exception)
        {
            // Log the failure without the learner's text.
            loggerFactory.CreateLogger(typeof(VectorizationEndpoints)).LogError(
                exception,
                "Vectorization failed for {DocumentCount} documents with {TotalLength} UTF-16 code units in total",
                request.Documents?.Count,
                request.Documents?.Sum(document => (long)(document?.Length ?? 0)));
            return LabProblems.ServerError("Vectorization failed", new LabError(VectorizationErrorCodes.VectorizationFailed));
        }

        return outcome.Value is { } result
            ? TypedResults.Ok(VectorizationResponse.From(result))
            : LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, outcome.Errors);
    }
}
