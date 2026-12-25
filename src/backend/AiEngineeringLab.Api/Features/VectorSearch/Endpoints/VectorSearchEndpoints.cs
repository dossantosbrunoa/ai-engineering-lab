using AiEngineeringLab.Api.Features.VectorSearch.Application;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Files;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Ollama;
using AiEngineeringLab.Api.Http;
using AiEngineeringLab.Application.Errors;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector.EntityFrameworkCore;

namespace AiEngineeringLab.Api.Features.VectorSearch.Endpoints;

public static class VectorSearchEndpoints
{
    private const long MaxRequestBodyBytes = 32 * 1024;
    private const string Prefix = "/api/labs/vector-search";
    private const string InvalidRequestTitle = "Invalid vector search request";

    /// <summary>
    /// Registers the settings, the database, the Ollama client and the services. Nothing connects at startup: the
    /// database and Ollama are contacted only by LAB-004 requests, so the other labs work without them.
    /// </summary>
    public static IServiceCollection AddVectorSearch(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<VectorSearchOptions>(configuration.GetSection(VectorSearchOptions.SectionName));
        services.AddSingleton<VectorSearchDataSource>();
        services.AddDbContext<VectorSearchDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<VectorSearchDataSource>().DataSource, npgsql => npgsql.UseVector()));
        services.AddHttpClient<IVectorSearchOllamaClient, VectorSearchOllamaClient>((provider, httpClient) =>
        {
            httpClient.BaseAddress = VectorSearchOllamaClient.WithTrailingSlash(
                provider.GetRequiredService<IOptions<VectorSearchOptions>>().Value.OllamaBaseUrl);
            // The client applies its own time limit, so it can tell a timeout from a cancelled request.
            httpClient.Timeout = Timeout.InfiniteTimeSpan;
        });
        services.AddSingleton<OperationGate>();
        services.AddSingleton<ICorpusReader, CorpusReader>();
        services.AddSingleton<SeedJob>();
        services.AddHostedService(provider => provider.GetRequiredService<SeedJob>());
        services.AddScoped<IVectorSearchDatabase, VectorSearchDatabase>();
        services.AddScoped<IVectorRecordsRepository, VectorRecordsRepository>();
        services.AddScoped<IVectorIndexBuildsRepository, VectorIndexBuildsRepository>();
        services.AddScoped<IndexRunner>();
        services.AddScoped<StatusRunner>();
        services.AddScoped<SeedRunner>();
        services.AddScoped<VectorSearchRunner>();
        return services;
    }

    // Every endpoint is a POST with a JSON body, so the shared frontend helper (src/lib/labApi.ts) is reused as is.
    public static IEndpointRouteBuilder MapVectorSearchEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(Prefix);

        group.MapPost("/status", (HttpContext http, StatusRunner runner, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: false, _ => [], async (_, _) => Ok(await runner.GetAsync(token))));

        group.MapPost("/setup", (HttpContext http, StatusRunner runner, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: true, _ => [], async (_, _) => Ok(await runner.PrepareDatabaseAsync(token))));

        // The loading runs in the background (SeedJob, ADR-009): start checks what it can at once, then answers while the
        // loading goes on, holding the operation gate until it ends. It also builds the HNSW and IVFFlat indexes.
        // There is nothing to choose: the loading always stores every passage of the corpus.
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

        group.MapPost("/search", (HttpContext http, VectorSearchRunner runner, CancellationToken token) =>
            Handle<SearchRequest>(http, token, gated: true, VectorSearchValidator.ValidateSearch, async (request, _) =>
                ToResult(await runner.SearchAsync(request, token))));

        return endpoints;
    }

    /// <summary>
    /// The steps shared by every endpoint: read and validate the body, take the operation gate when the endpoint
    /// changes data or measures it, run, and turn database failures into stable codes. An endpoint that hands the gate to
    /// work that outlives the request takes it from the <see cref="GateHold"/>; otherwise it is released at the end.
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
        if (gated && !gate.Held) return Problem(new LabError(VectorSearchErrorCodes.OperationBusy));

        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(VectorSearchEndpoints));
        try
        {
            return await run(request, gate);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The learner cancelled the request (or closed the page): nobody is waiting for an answer.
            logger.LogInformation("Vector database request cancelled by the client");
            return Results.Empty;
        }
        catch (Exception exception)
        {
            // Log only the kind of failure: a message could contain SQL, connection details or the learner's text.
            var code = DatabaseErrors.Classify(exception) ?? VectorSearchErrorCodes.Failed;
            logger.LogError("Vector database request failed with {ExceptionType} ({Code})", exception.GetType().FullName, code);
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
        VectorSearchErrorCodes.DatabaseNotPrepared => LabProblems.Conflict("The database is not prepared", error),
        VectorSearchErrorCodes.CorpusMissing => LabProblems.Conflict("The corpus is missing", error),
        VectorSearchErrorCodes.CorpusInvalid => LabProblems.Conflict("The corpus is invalid", error),
        VectorSearchErrorCodes.CorpusMismatch => LabProblems.Conflict("Stored records come from another corpus", error),
        VectorSearchErrorCodes.EmbeddingModelChanged => LabProblems.Conflict("The embedding model changed", error),
        VectorSearchErrorCodes.IndexNotReady => LabProblems.Conflict("The index is not built", error),
        VectorSearchErrorCodes.NotEnoughRecords => LabProblems.Conflict("Not enough records", error),
        VectorSearchErrorCodes.OperationBusy => LabProblems.Conflict("Another operation is running", error),
        VectorSearchErrorCodes.ProbesOutOfRange => LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, [error]),
        VectorSearchErrorCodes.DatabaseUnavailable => LabProblems.Upstream(StatusCodes.Status503ServiceUnavailable, "The database is not reachable", error),
        VectorSearchErrorCodes.DatabaseTimeout => LabProblems.Upstream(StatusCodes.Status504GatewayTimeout, "The database did not answer in time", error),
        VectorSearchErrorCodes.ServiceUnavailable => LabProblems.Upstream(StatusCodes.Status503ServiceUnavailable, "Ollama is not reachable", error),
        VectorSearchErrorCodes.ModelNotAvailable => LabProblems.Upstream(StatusCodes.Status503ServiceUnavailable, "The embedding model is not available", error),
        VectorSearchErrorCodes.Timeout => LabProblems.Upstream(StatusCodes.Status504GatewayTimeout, "Ollama did not answer in time", error),
        VectorSearchErrorCodes.InvalidResponse => LabProblems.Upstream(StatusCodes.Status502BadGateway, "Ollama returned invalid embeddings", error),
        VectorSearchErrorCodes.EmbeddingFailed => LabProblems.Upstream(StatusCodes.Status502BadGateway, "Ollama could not create the embeddings", error),
        _ => LabProblems.ServerError("Vector database request failed", new LabError(VectorSearchErrorCodes.Failed)),
    };
}
