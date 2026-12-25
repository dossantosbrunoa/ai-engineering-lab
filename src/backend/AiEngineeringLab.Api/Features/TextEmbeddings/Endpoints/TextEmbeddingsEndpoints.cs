using AiEngineeringLab.Api.Features.TextEmbeddings.Application;
using AiEngineeringLab.Api.Features.TextEmbeddings.Application.Interfaces;
using AiEngineeringLab.Api.Features.TextEmbeddings.Application.Results;
using AiEngineeringLab.Api.Features.TextEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure;
using AiEngineeringLab.Api.Features.TextEmbeddings.Infrastructure.Ollama;
using AiEngineeringLab.Api.Http;
using AiEngineeringLab.Application.Errors;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.TextEmbeddings.Endpoints;

public static class TextEmbeddingsEndpoints
{
    private const string InvalidRequestTitle = "Invalid text embeddings request";
    private const long MaxRequestBodyBytes = 32 * 1024;

    /// <summary>Registers the settings, the Ollama client and the runner. Ollama is not contacted at startup.</summary>
    public static IServiceCollection AddTextEmbeddings(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<TextEmbeddingsOptions>(configuration.GetSection(TextEmbeddingsOptions.SectionName));
        services.AddHttpClient<ITextEmbeddingsOllamaClient, TextEmbeddingsOllamaClient>((provider, httpClient) =>
        {
            httpClient.BaseAddress = TextEmbeddingsOllamaClient.WithTrailingSlash(
                provider.GetRequiredService<IOptions<TextEmbeddingsOptions>>().Value.OllamaBaseUrl);
            // The client applies its own time limit, so it can tell a timeout from a cancelled request.
            httpClient.Timeout = Timeout.InfiniteTimeSpan;
        });
        services.AddScoped<TextEmbeddingsRunner>();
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
        IOptions<TextEmbeddingsOptions> options,
        TextEmbeddingsRunner runner,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var (request, problem) = await LabRequestReader.ReadAsync<TextEmbeddingsRequest>(
            httpRequest, jsonOptions, MaxRequestBodyBytes, InvalidRequestTitle, cancellationToken);
        if (request is null) return problem!;

        var errors = TextEmbeddingsValidator.Validate(request);
        if (errors.Count > 0) return LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, errors);

        var logger = loggerFactory.CreateLogger(typeof(TextEmbeddingsEndpoints));
        TextEmbeddingsOutcome outcome;
        try
        {
            outcome = await runner.RunAsync(request, cancellationToken);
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

        return outcome.Response is { } response ? TypedResults.Ok(response) : Problem(outcome.ErrorCode!, options.Value.Model);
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
