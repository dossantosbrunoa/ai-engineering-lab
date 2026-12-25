using AiEngineeringLab.Api.Http;
using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Application.UseCases.TokenEmbeddings;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using static AiEngineeringLab.Application.UseCases.TokenEmbeddings.TokenEmbeddingsErrorCodes;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings;

/// <summary>
/// LAB-007 endpoints (ADR-010). Nothing is read at start-up, so the API and the other labs work without the model
/// files. Only Run layers takes the gate; Tokenize and Compare table rows read the files directly.
/// </summary>
public static class TokenEmbeddingsEndpoints
{
    private const long MaxRequestBodyBytes = 1024 * 1024;
    private const string Prefix = "/api/labs/token-embeddings";
    private const string InvalidRequestTitle = "Invalid token embeddings request";

    public static IServiceCollection AddTokenEmbeddings(this IServiceCollection services, IConfiguration configuration)
    {
        // A zero or negative timeout, or no thread, would fail every request without the lab's own error code, so the
        // API refuses to start with them instead.
        services.AddOptions<TokenEmbeddingsSettings>()
            .Bind(configuration.GetSection(TokenEmbeddingsSettings.SectionName))
            .Validate(settings => settings.Timeout > TimeSpan.Zero, "TokenEmbeddings:Timeout must be greater than zero.")
            .Validate(settings => settings.MaxDegreeOfParallelism >= 1, "TokenEmbeddings:MaxDegreeOfParallelism must be at least 1.")
            .ValidateOnStart();
        services.AddSingleton<TokenEmbeddingsGate>();
        services.AddScoped<TokenEmbeddingsUseCase>();
        return services;
    }

    // Every endpoint is a POST with a JSON body, so the shared frontend helper (src/lib/labApi.ts) is reused as is.
    public static IEndpointRouteBuilder MapTokenEmbeddingsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(Prefix);

        group.MapPost("/tokenize", (HttpContext http, TokenEmbeddingsUseCase useCase, CancellationToken token) =>
            HandleAsync<TokenizeRequest, TokenizeResult, TokenizeResponse>(
                http, token, ValidateTexts, (request, _) => useCase.Tokenize(request.ToInput()), TokenizeResponse.From));

        group.MapPost("/compare-rows", (HttpContext http, TokenEmbeddingsUseCase useCase, CancellationToken token) =>
            HandleAsync<SelectionRequest, CompareRowsResult, CompareRowsResponse>(
                http, token, ValidateTexts, (request, _) => useCase.CompareRows(request.ToInput()), CompareRowsResponse.From));

        group.MapPost("/run-layers", (HttpContext http, TokenEmbeddingsUseCase useCase, CancellationToken token) =>
            HandleAsync<SelectionRequest, RunLayersResult, RunLayersResponse>(
                http, token, ValidateTexts, (request, cancellation) => useCase.RunLayers(request.ToInput(), cancellation), RunLayersResponse.From, gated: true));

        return endpoints;
    }

    private static IReadOnlyList<LabError> ValidateTexts(TokenizeRequest request) =>
        TokenEmbeddingsValidator.ValidateTexts(request.TextA, request.TextB);

    private static IReadOnlyList<LabError> ValidateTexts(SelectionRequest request) =>
        TokenEmbeddingsValidator.ValidateTexts(request.TextA, request.TextB);

    /// <summary>
    /// The steps shared by the endpoints: read the body, check the texts, take the gate when needed, run under the time
    /// limit, and turn failures into stable codes. Neither the learner's text nor an exception message is logged.
    /// </summary>
    private static async Task<IResult> HandleAsync<TRequest, TResult, TResponse>(
        HttpContext http,
        CancellationToken requestAborted,
        Func<TRequest, IReadOnlyList<LabError>> validateTexts,
        Func<TRequest, CancellationToken, Outcome<TResult>> run,
        Func<TResult, TResponse> toResponse,
        bool gated = false)
        where TRequest : class
        where TResult : class
        where TResponse : class
    {
        var services = http.RequestServices;
        var (request, problem) = await LabRequestReader.ReadAsync<TRequest>(
            http.Request, services.GetRequiredService<IOptions<JsonOptions>>(), MaxRequestBodyBytes,
            InvalidRequestTitle, requestAborted);
        if (request is null) return problem!;

        // Text checks need no model files and no gate, so an invalid text is reported even while the model is busy.
        var textErrors = validateTexts(request);
        if (textErrors.Count > 0) return LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, textErrors);

        using var lease = gated ? services.GetRequiredService<TokenEmbeddingsGate>().TryEnter() : null;
        if (gated && lease is null) return Problem(new LabError(OperationBusy));

        var settings = services.GetRequiredService<IOptions<TokenEmbeddingsSettings>>().Value;
        using var timeout = new CancellationTokenSource(settings.Timeout);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(requestAborted, timeout.Token);
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(TokenEmbeddingsEndpoints));
        try
        {
            // The calculation runs on this request's thread and returns only after its parallel loops have stopped,
            // so the gate (disposed after this method) is never released while work is still running.
            var outcome = run(request, linked.Token);
            // Every error an outcome carries is about the request (texts, token counts, positions, IDs): 400.
            return outcome.Value is { } result
                ? TypedResults.Ok(toResponse(result))
                : LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, outcome.Errors);
        }
        catch (ModelFilesException exception)
        {
            logger.LogWarning("Token embeddings model files cannot be used: {Code} {Reason}", exception.Code, exception.Reason);
            var parameters = new Dictionary<string, object>();
            if (exception.Files is { } files) parameters["files"] = files;
            if (exception.Reason is { } reason) parameters["reason"] = reason;
            return Problem(new LabError(exception.Code, null, parameters));
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !requestAborted.IsCancellationRequested)
        {
            logger.LogWarning("Token embeddings calculation stopped after {Seconds} s", settings.Timeout.TotalSeconds);
            return Problem(new LabError(ComputationTimeout, null, new Dictionary<string, object> { ["seconds"] = (int)settings.Timeout.TotalSeconds }));
        }
        catch (OperationCanceledException) when (requestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Token embeddings request cancelled by the client");
            return Results.Empty;
        }
        catch (Exception exception)
        {
            logger.LogError("Token embeddings request failed with {ExceptionType}", exception.GetType().FullName);
            return Problem(new LabError(Failed));
        }
    }

    /// <summary>The status and title of each non-validation code. Texts are for developers; the page translates the code.</summary>
    private static IResult Problem(LabError error) => error.Code switch
    {
        ModelFilesMissing => LabProblems.Conflict("The model files are missing", error),
        ModelFilesInvalid => LabProblems.Conflict("The model files are invalid", error),
        OperationBusy => LabProblems.Conflict("Another calculation is running", error),
        ComputationTimeout => LabProblems.Timeout("The calculation took too long", error),
        _ => LabProblems.ServerError("Token embeddings request failed", new LabError(Failed)),
    };
}
