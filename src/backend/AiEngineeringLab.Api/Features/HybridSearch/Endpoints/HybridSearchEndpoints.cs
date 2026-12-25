using AiEngineeringLab.Api.Features.HybridSearch.Application;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Ollama;
using AiEngineeringLab.Api.Http;
using AiEngineeringLab.Application.Errors;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector.EntityFrameworkCore;

namespace AiEngineeringLab.Api.Features.HybridSearch.Endpoints;

public static class HybridSearchEndpoints
{
    private const string Prefix = "/api/labs/hybrid-search";
    private const long MaxRequestBodyBytes = 32 * 1024;
    private const string InvalidRequestTitle = "Invalid hybrid search request";

    /// <summary>
    /// Registers the settings, the database, the Ollama client and the services. Nothing connects at startup: the
    /// database and Ollama are contacted only by LAB-005 requests, so the other labs work without them.
    /// </summary>
    public static IServiceCollection AddHybridSearch(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<HybridSearchOptions>(configuration.GetSection(HybridSearchOptions.SectionName));
        services.AddSingleton<HybridSearchDataSource>();
        // The migration history lives in this lab's own schema, set here so the API and `dotnet ef` see the same table.
        services.AddDbContext<HybridSearchDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<HybridSearchDataSource>().DataSource, npgsql => npgsql
                .UseVector()
                .MigrationsHistoryTable(HybridSearchDbContext.MigrationsHistoryTable, HybridSearchDbContext.Schema)));
        services.AddHttpClient<IHybridSearchOllamaClient, HybridSearchOllamaClient>((provider, httpClient) =>
        {
            httpClient.BaseAddress = HybridSearchOllamaClient.WithTrailingSlash(
                provider.GetRequiredService<IOptions<HybridSearchOptions>>().Value.OllamaBaseUrl);
            // The client applies its own time limit, so it can tell a timeout from a cancelled request.
            httpClient.Timeout = Timeout.InfiniteTimeSpan;
        });
        services.AddSingleton<OperationGate>();
        services.AddSingleton<ICorpusReader, CorpusReader>();
        services.AddSingleton<IExampleSearchesReader, ExampleSearchesReader>();
        services.AddSingleton<SeedJob>();
        services.AddHostedService(provider => provider.GetRequiredService<SeedJob>());
        services.AddScoped<IHybridSearchDatabase, HybridSearchDatabase>();
        services.AddScoped<ICollectionRepository, CollectionRepository>();
        services.AddScoped<IPassagesRepository, PassagesRepository>();
        services.AddScoped<CollectionRunner>();
        services.AddScoped<StatusRunner>();
        services.AddScoped<SeedRunner>();
        services.AddScoped<HybridSearchRunner>();
        return services;
    }

    // Every endpoint is a POST with a JSON body, so the shared frontend helper (src/lib/labApi.ts) is reused as is.
    public static IEndpointRouteBuilder MapHybridSearchEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(Prefix);

        group.MapPost("/status", (HttpContext http, StatusRunner runner, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: false, _ => [], async (_, _) => Ok(await runner.GetAsync(token))));

        group.MapPost("/setup", (HttpContext http, StatusRunner runner, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: true, _ => [], async (_, _) => Ok(await runner.PrepareDatabaseAsync(token))));

        // The loading runs in the background (SeedJob, ADR-009): start checks what it can at once, writes the collection
        // row, then answers while the loading goes on, holding the operation gate until it ends.
        group.MapPost("/seed/start", (HttpContext http, SeedRunner runner, SeedJob job, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: true, _ => [], async (_, gate) =>
            {
                var plan = await runner.PrepareAsync(token);
                return plan.Value is { } value ? Ok(job.Start(value, gate.Take())) : Problem(plan.Error!);
            }));

        group.MapPost("/seed/progress", (HttpContext http, SeedJob job, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: false, _ => [], (_, _) => Task.FromResult(Ok(job.Progress))));

        group.MapPost("/seed/cancel", (HttpContext http, SeedJob job, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: false, _ => [], (_, _) => Task.FromResult(Ok(job.Cancel()))));

        group.MapPost("/search", (HttpContext http, HybridSearchRunner runner, CancellationToken token) =>
            Handle<SearchRequest>(http, token, gated: true, HybridSearchValidator.ValidateSearch, async (request, _) =>
                ToResult(await runner.SearchAsync(request, token))));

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

        using var gate = new GateHold(gated ? services.GetRequiredService<OperationGate>().TryEnter() : null);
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
            var code = DatabaseErrors.Classify(exception) ?? HybridSearchErrorCodes.Failed;
            logger.LogError("Hybrid search request failed with {ExceptionType} ({Code})", exception.GetType().FullName, code);
            return Problem(new LabError(code));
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

    private static IResult ToResult<T>(Outcome<T> outcome) where T : class =>
        outcome.Value is { } value ? TypedResults.Ok(value) : Problem(outcome.Error!);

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
