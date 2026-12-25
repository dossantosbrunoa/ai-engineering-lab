using AiEngineeringLab.Api.Http;
using AiEngineeringLab.Application.Database;
using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Application.UseCases.HybridSearch;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.HybridSearch;

public static class HybridSearchEndpoints
{
    private const string Prefix = "/api/labs/hybrid-search";
    private const long MaxRequestBodyBytes = 32 * 1024;
    private const string InvalidRequestTitle = "Invalid hybrid search request";

    /// <summary>
    /// Registers the lab's operations. Nothing connects at startup: the database and Ollama are contacted only by LAB-005
    /// requests, so the other labs work without them.
    /// </summary>
    public static IServiceCollection AddHybridSearch(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<HybridSearchSettings>(configuration.GetSection(HybridSearchSettings.SectionName));
        services.AddSingleton<HybridSearchGate>();
        services.AddSingleton<SeedJob>();
        services.AddHostedService(provider => provider.GetRequiredService<SeedJob>());
        services.AddScoped<CollectionService>();
        services.AddScoped<StatusUseCase>();
        services.AddScoped<SeedUseCase>();
        services.AddScoped<HybridSearchUseCase>();
        return services;
    }

    // Every endpoint is a POST with a JSON body, so the shared frontend helper (src/lib/labApi.ts) is reused as is.
    public static IEndpointRouteBuilder MapHybridSearchEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(Prefix);

        group.MapPost("/status", (HttpContext http, StatusUseCase useCase, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: false, _ => [], async (_, _) => Ok(StatusResponse.From(await useCase.GetAsync(token)))));

        group.MapPost("/setup", (HttpContext http, StatusUseCase useCase, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: true, _ => [], async (_, _) => Ok(StatusResponse.From(await useCase.PrepareDatabaseAsync(token)))));

        // The loading runs in the background (SeedJob, ADR-009): start checks what it can at once, writes the collection
        // row, then answers while the loading goes on, holding the operation gate until it ends.
        group.MapPost("/seed/start", (HttpContext http, SeedUseCase useCase, SeedJob job, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: true, _ => [], async (_, gate) =>
            {
                var plan = await useCase.PrepareAsync(token);
                return plan.Value is { } value ? Ok(SeedProgressResponse.From(job.Start(value, gate.Take()))) : Problem(plan.Error!);
            }));

        group.MapPost("/seed/progress", (HttpContext http, SeedJob job, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: false, _ => [], (_, _) => Task.FromResult(Ok(SeedProgressResponse.From(job.Progress)))));

        group.MapPost("/seed/cancel", (HttpContext http, SeedJob job, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: false, _ => [], (_, _) => Task.FromResult(Ok(SeedProgressResponse.From(job.Cancel())))));

        group.MapPost("/search", (HttpContext http, HybridSearchUseCase useCase, CancellationToken token) =>
            Handle<SearchRequest>(http, token, gated: true, request => HybridSearchValidator.ValidateSearch(request.ToInput()), async (request, _) =>
            {
                var outcome = await useCase.SearchAsync(request.ToInput(), token);
                return outcome.Value is { } result ? Ok(SearchResponse.From(result)) : Problem(outcome.Error!);
            }));

        return endpoints;
    }

    /// <summary>
    /// The steps shared by every endpoint: read and validate the body, take the operation gate when the endpoint
    /// changes or reads the collection, run, and turn database failures into stable codes. Neither the search text nor
    /// any exception message is logged.
    /// </summary>
    private static async Task<IResult> Handle<TRequest>(
        HttpContext http,
        CancellationToken cancellationToken,
        bool gated,
        Func<TRequest, IReadOnlyList<LabError>> validate,
        Func<TRequest, GateHold, Task<IResult>> run)
        where TRequest : class
    {
        var services = http.RequestServices;
        var (request, problem) = await LabRequestReader.ReadAsync<TRequest>(
            http.Request, services.GetRequiredService<IOptions<JsonOptions>>(), MaxRequestBodyBytes,
            InvalidRequestTitle, cancellationToken);
        if (request is null) return problem!;

        var errors = validate(request);
        if (errors.Count > 0) return LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, errors);

        using var gate = new GateHold(gated ? services.GetRequiredService<HybridSearchGate>().TryEnter() : null);
        if (gated && !gate.Held) return Problem(new LabError(HybridSearchErrorCodes.OperationBusy));

        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(HybridSearchEndpoints));
        try
        {
            return await run(request, gate);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("Hybrid search request cancelled by the client");
            return Results.Empty;
        }
        catch (Exception exception)
        {
            // Log only the kind of failure: a message could contain SQL, connection details or the learner's text.
            var error = HybridSearchErrors.Database(services.GetRequiredService<IDatabaseFailureClassifier>().Classify(exception));
            logger.LogError("Hybrid search request failed with {ExceptionType} ({Code})", exception.GetType().FullName, error.Code);
            return Problem(error);
        }
    }

    private static IResult Ok<T>(T value) => TypedResults.Ok(value);

    /// <summary>The operation gate's lease for one request: released at the end of the request unless taken.</summary>
    private sealed class GateHold(IDisposable? lease) : IDisposable
    {
        private IDisposable? lease = lease;

        public bool Held => lease is not null;

        /// <summary>Hands the lease over; the request no longer releases it.</summary>
        public IDisposable Take()
        {
            var taken = lease ?? throw new InvalidOperationException("The gate is not held.");
            lease = null;
            return taken;
        }

        public void Dispose() => lease?.Dispose();
    }

    /// <summary>The status and title of each error code. Texts are for developers; the page translates the code.</summary>
    public static IResult Problem(LabError error) => error.Code switch
    {
        HybridSearchErrorCodes.DatabaseNotPrepared => LabProblems.Conflict("The database is not prepared", error),
        HybridSearchErrorCodes.CorpusMissing => LabProblems.Conflict("The corpus is missing", error),
        HybridSearchErrorCodes.CorpusInvalid => LabProblems.Conflict("The corpus is invalid", error),
        HybridSearchErrorCodes.CorpusMismatch => LabProblems.Conflict("Stored passages come from another corpus", error),
        HybridSearchErrorCodes.CollectionIncomplete => LabProblems.Conflict("The collection is not fully loaded", error),
        HybridSearchErrorCodes.EmbeddingModelChanged => LabProblems.Conflict("The embedding model changed", error),
        HybridSearchErrorCodes.OperationBusy => LabProblems.Conflict("Another operation is running", error),
        HybridSearchErrorCodes.DatabaseUnavailable => LabProblems.Upstream(StatusCodes.Status503ServiceUnavailable, "The database is not reachable", error),
        HybridSearchErrorCodes.DatabaseTimeout => LabProblems.Upstream(StatusCodes.Status504GatewayTimeout, "The database did not answer in time", error),
        HybridSearchErrorCodes.ServiceUnavailable => LabProblems.Upstream(StatusCodes.Status503ServiceUnavailable, "Ollama is not reachable", error),
        HybridSearchErrorCodes.ModelNotAvailable => LabProblems.Upstream(StatusCodes.Status503ServiceUnavailable, "The embedding model is not available", error),
        HybridSearchErrorCodes.Timeout => LabProblems.Upstream(StatusCodes.Status504GatewayTimeout, "Ollama did not answer in time", error),
        HybridSearchErrorCodes.InvalidResponse => LabProblems.Upstream(StatusCodes.Status502BadGateway, "Ollama returned invalid embeddings", error),
        HybridSearchErrorCodes.EmbeddingFailed => LabProblems.Upstream(StatusCodes.Status502BadGateway, "Ollama could not create the embeddings", error),
        _ => LabProblems.ServerError("Hybrid search request failed", new LabError(HybridSearchErrorCodes.Failed)),
    };
}
