using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.Tokenization;

// Mirrors ChunkingEndpoints on purpose: request reading and problem details are not shared yet,
// because this is only their second use (decision recorded in docs/labs/LAB-002-tokenization.md).
public static class TokenizationEndpoints
{
    // Placeholders until the project has a public URL.
    private const string ValidationProblemType = "https://github.com/ai-engineering-lab/errors/validation";
    private const string ServerProblemType = "https://github.com/ai-engineering-lab/errors/server";

    public static IEndpointRouteBuilder MapTokenizationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/labs/tokenization/run", RunAsync).WithName("RunTokenization");
        return endpoints;
    }

    // The body is read manually so malformed JSON and oversized bodies return the same
    // stable error contract as validation errors, instead of an empty framework 400.
    private static async Task<IResult> RunAsync(
        HttpRequest httpRequest,
        IOptions<JsonOptions> jsonOptions,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        if (httpRequest.ContentLength > TokenizationLimits.MaxRequestBodyBytes)
        {
            return Problem(StatusCodes.Status413PayloadTooLarge, "Request body too large", InvalidRequest());
        }

        var bodySizeFeature = httpRequest.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (bodySizeFeature is { IsReadOnly: false })
        {
            bodySizeFeature.MaxRequestBodySize = TokenizationLimits.MaxRequestBodyBytes;
        }

        TokenizationRequest? request;
        try
        {
            request = await JsonSerializer.DeserializeAsync<TokenizationRequest>(
                httpRequest.Body, jsonOptions.Value.SerializerOptions, cancellationToken);
        }
        catch (JsonException)
        {
            return Problem(StatusCodes.Status400BadRequest, "Invalid tokenization request", InvalidRequest());
        }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Problem(StatusCodes.Status413PayloadTooLarge, "Request body too large", InvalidRequest());
        }

        if (request is null)
        {
            return Problem(StatusCodes.Status400BadRequest, "Invalid tokenization request", InvalidRequest());
        }

        TokenizationOutcome outcome;
        try
        {
            outcome = TokenizationRunner.Run(request);
        }
        catch (Exception exception)
        {
            // Log the failure without the learner's text.
            loggerFactory.CreateLogger(typeof(TokenizationEndpoints)).LogError(
                exception, "Tokenization failed for a text of {Length} UTF-16 code units", request.Text?.Length);
            return Results.Json(
                new TokenizationProblem(ServerProblemType, "Tokenization failed", StatusCodes.Status500InternalServerError,
                    [new TokenizationError(TokenizationErrorCodes.TokenizationFailed)]),
                statusCode: StatusCodes.Status500InternalServerError,
                contentType: "application/problem+json");
        }

        return outcome.IsValid
            ? TypedResults.Ok(outcome.Response)
            : Problem(StatusCodes.Status400BadRequest, "Invalid tokenization request", [.. outcome.Errors]);
    }

    private static TokenizationError InvalidRequest() => new(TokenizationErrorCodes.InvalidRequest);

    private static IResult Problem(int status, string title, params TokenizationError[] errors) =>
        Results.Json(
            new TokenizationProblem(ValidationProblemType, title, status, errors),
            statusCode: status,
            contentType: "application/problem+json");
}
