using AiEngineeringLab.Api.Http;
using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Application.UseCases.TextEmbeddings;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.TextEmbeddings;

public static class TextEmbeddingsEndpoints
{
    private const string InvalidRequestTitle = "Invalid text embeddings request";
    private const long MaxRequestBodyBytes = 32 * 1024;

    /// <summary>Registers the settings and the use case.</summary>
    public static IServiceCollection AddTextEmbeddings(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TextEmbeddingsSettings>(configuration.GetSection(TextEmbeddingsSettings.SectionName));
        services.AddScoped<TextEmbeddingsUseCase>();
        return services;
    }

    public static IEndpointRouteBuilder MapTextEmbeddingsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/labs/text-embeddings/run", RunAsync).WithName("RunTextEmbeddings");
        return endpoints;
    }

    private static async Task<IResult> RunAsync(
        HttpRequest httpRequest,
        IOptions<JsonOptions> jsonOptions,
        IOptions<TextEmbeddingsSettings> settings,
        TextEmbeddingsUseCase useCase,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var (request, problem) = await LabRequestReader.ReadAsync<TextEmbeddingsRequest>(
            httpRequest, jsonOptions, MaxRequestBodyBytes, InvalidRequestTitle, cancellationToken);
        if (request is null) return problem!;

        var input = request.ToInput();
        var errors = TextEmbeddingsValidator.Validate(input);
        if (errors.Count > 0) return LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, errors);

        var logger = loggerFactory.CreateLogger(typeof(TextEmbeddingsEndpoints));
        Outcome<TextEmbeddingsResult> outcome;
        try
        {
            outcome = await useCase.RunAsync(input, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The learner cancelled the request (or closed the page): nobody is waiting for an answer.
            logger.LogInformation("Text embeddings request cancelled by the client");
            return Results.Empty;
        }
        catch (Exception exception)
        {
            // Log only the kind of failure: an exception message could repeat part of the learner's text.
            logger.LogError(
                "Text embeddings failed with {ExceptionType} for texts of {LengthA} and {LengthB} UTF-16 code units",
                exception.GetType().FullName,
                request.TextA!.Length,
                request.TextB!.Length);
            return LabProblems.ServerError("Text embeddings failed", new LabError(TextEmbeddingsErrorCodes.Failed));
        }

        return outcome.Value is { } result ? TypedResults.Ok(TextEmbeddingsResponse.From(result)) : Problem(outcome.Error!.Code, settings.Value.Model);
    }

    private static IResult Problem(string errorCode, string model) => errorCode switch
    {
        TextEmbeddingsErrorCodes.ServiceUnavailable => LabProblems.Upstream(
            StatusCodes.Status503ServiceUnavailable, "Ollama is not reachable", new LabError(errorCode)),
        TextEmbeddingsErrorCodes.ModelNotAvailable => LabProblems.Upstream(
            StatusCodes.Status503ServiceUnavailable, "The embedding model is not available", new LabError(
                errorCode, Parameters: new Dictionary<string, object> { ["model"] = model })),
        TextEmbeddingsErrorCodes.Timeout => LabProblems.Upstream(
            StatusCodes.Status504GatewayTimeout, "Ollama did not answer in time", new LabError(errorCode)),
        TextEmbeddingsErrorCodes.InvalidResponse => LabProblems.Upstream(
            StatusCodes.Status502BadGateway, "Ollama returned invalid embeddings", new LabError(errorCode)),
        _ => LabProblems.Upstream(
            StatusCodes.Status502BadGateway, "Ollama could not create the embeddings", new LabError(TextEmbeddingsErrorCodes.Failed)),
    };
}
