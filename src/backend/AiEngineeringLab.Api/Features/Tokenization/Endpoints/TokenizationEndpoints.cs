using AiEngineeringLab.Api.Features.Tokenization.Application;
using AiEngineeringLab.Api.Features.Tokenization.Application.Results;
using AiEngineeringLab.Api.Features.Tokenization.Domain;
using AiEngineeringLab.Api.Http;
using AiEngineeringLab.Application.Errors;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.Tokenization.Endpoints;

// Reading the request and returning problem details are shared by the labs (Http folder) since LAB-002,
// their third use (decision recorded in docs/labs/LAB-002-text-vectorization.md).
public static class TokenizationEndpoints
{
    private const string InvalidRequestTitle = "Invalid tokenization request";
    private const long MaxRequestBodyBytes = 1_048_576; // 1 MiB, the same transport limit as LAB-001.

    /// <summary>Registers the services of the tokenization lab.</summary>
    public static IServiceCollection AddTokenization(this IServiceCollection services)
    {
        services.AddScoped<TokenizationRunner>();
        return services;
    }

    public static IEndpointRouteBuilder MapTokenizationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/labs/tokenization/run", RunAsync).WithName("RunTokenization");
        return endpoints;
    }

    private static async Task<IResult> RunAsync(
        HttpRequest httpRequest,
        IOptions<JsonOptions> jsonOptions,
        TokenizationRunner runner,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var (request, problem) = await LabRequestReader.ReadAsync<TokenizationRequest>(
            httpRequest, jsonOptions, MaxRequestBodyBytes, InvalidRequestTitle, cancellationToken);
        if (request is null) return problem!;

        TokenizationOutcome outcome;
        try
        {
            outcome = runner.Run(request);
        }
        catch (Exception exception)
        {
            // Log the failure without the learner's text.
            loggerFactory.CreateLogger(typeof(TokenizationEndpoints)).LogError(
                exception, "Tokenization failed for a text of {Length} UTF-16 code units", request.Text?.Length);
            return LabProblems.ServerError("Tokenization failed", new LabError(TokenizationErrorCodes.TokenizationFailed));
        }

        return outcome.IsValid
            ? TypedResults.Ok(outcome.Response)
            : LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, outcome.Errors);
    }
}
