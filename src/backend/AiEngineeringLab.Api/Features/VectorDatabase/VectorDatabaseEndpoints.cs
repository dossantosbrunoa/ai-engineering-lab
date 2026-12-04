using AiEngineeringLab.Api.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Pgvector.EntityFrameworkCore;

namespace AiEngineeringLab.Api.Features.VectorDatabase;

public static class VectorDatabaseEndpoints
{
    private const string Prefix = "/api/labs/vector-database";
    private const string InvalidRequestTitle = "Invalid vector database request";

    /// <summary>
    /// Registers the settings, the database, the Ollama client and the services. Nothing connects at startup: the
    /// database and Ollama are contacted only by LAB-004 requests, so the other labs work without them.
    /// </summary>
    public static IServiceCollection AddVectorDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<VectorDatabaseOptions>(configuration.GetSection(VectorDatabaseOptions.SectionName));
        services.AddSingleton<VectorDatabaseDataSource>();
        services.AddDbContext<VectorDatabaseDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<VectorDatabaseDataSource>().DataSource, npgsql => npgsql.UseVector()));
        services.AddHttpClient<VectorDatabaseOllamaClient>((provider, httpClient) =>
        {
            httpClient.BaseAddress = VectorDatabaseOptions.WithTrailingSlash(
                provider.GetRequiredService<IOptions<VectorDatabaseOptions>>().Value.OllamaBaseUrl);
            // The client applies its own time limit, so it can tell a timeout from a cancelled request.
            httpClient.Timeout = Timeout.InfiniteTimeSpan;
        });
        services.AddSingleton<OperationGate>();
        services.AddSingleton<CorpusReader>();
        services.AddSingleton<SeedJob>();
        services.AddHostedService(provider => provider.GetRequiredService<SeedJob>());
        services.AddScoped<VectorIndexes>();
        services.AddScoped<VectorCollection>();
        services.AddScoped<VectorSearch>();
        return services;
    }

    // Every endpoint is a POST with a JSON body, so the shared frontend helper (src/lib/labApi.ts) is reused as is.
    public static IEndpointRouteBuilder MapVectorDatabaseEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(Prefix);

        group.MapPost("/status", (HttpContext http, VectorCollection collection, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: false, _ => [], async (_, _) => Ok(await collection.StatusAsync(token))));

        group.MapPost("/setup", (HttpContext http, VectorCollection collection, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: true, _ => [], async (_, _) => Ok(await collection.PrepareAsync(token))));

        // The loading runs in the background (SeedJob, ADR-009): start checks what it can at once, then answers while the
        // loading goes on, holding the operation gate until it ends. It also builds the HNSW and IVFFlat indexes.
        group.MapPost("/seed/start", (HttpContext http, VectorCollection collection, SeedJob job, CancellationToken token) =>
            Handle<SeedRequest>(http, token, gated: true, VectorDatabaseValidator.ValidateSeed, async (request, gate) =>
            {
                var plan = await collection.PrepareSeedAsync(request.TargetSize!.Value, token);
                return plan.Value is { } value ? Ok(job.Start(value, gate.Take())) : Problem(plan.Error!);
            }));

        group.MapPost("/seed/progress", (HttpContext http, SeedJob job, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: false, _ => [], (_, _) => Task.FromResult(Ok(job.Progress))));

        group.MapPost("/seed/cancel", (HttpContext http, SeedJob job, CancellationToken token) =>
            Handle<EmptyRequest>(http, token, gated: false, _ => [], (_, _) => Task.FromResult(Ok(job.Cancel()))));

        group.MapPost("/search", (HttpContext http, VectorCollection collection, VectorSearch search, CancellationToken token) =>
            Handle<SearchRequest>(http, token, gated: true, VectorDatabaseValidator.ValidateSearch, async (request, _) =>
                await collection.IsPreparedAsync(token)
                    ? ToResult(await search.SearchAsync(request, token))
                    : Problem(new LabError(VectorDatabaseErrorCodes.DatabaseNotPrepared))));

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
            http.Request, services.GetRequiredService<IOptions<JsonOptions>>(), VectorDatabaseLimits.MaxRequestBodyBytes,
            InvalidRequestTitle, cancellationToken);
        if (request is null) return problem!;

        var errors = validate(request);
        if (errors.Count > 0) return LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, errors);

        using var gate = new GateHold(gated ? services.GetRequiredService<OperationGate>().TryEnter() : null);
        if (gated && !gate.Held) return Problem(new LabError(VectorDatabaseErrorCodes.OperationBusy));

        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(VectorDatabaseEndpoints));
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
            var code = DatabaseErrors.Classify(exception) ?? VectorDatabaseErrorCodes.Failed;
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
        VectorDatabaseErrorCodes.DatabaseNotPrepared => LabProblems.Conflict("The database is not prepared", error),
        VectorDatabaseErrorCodes.CorpusMissing => LabProblems.Conflict("The corpus is missing", error),
        VectorDatabaseErrorCodes.CorpusInvalid => LabProblems.Conflict("The corpus is invalid", error),
        VectorDatabaseErrorCodes.CorpusMismatch => LabProblems.Conflict("Stored records come from another corpus", error),
        VectorDatabaseErrorCodes.EmbeddingModelChanged => LabProblems.Conflict("The embedding model changed", error),
        VectorDatabaseErrorCodes.IndexNotReady => LabProblems.Conflict("The index is not built", error),
        VectorDatabaseErrorCodes.NotEnoughRecords => LabProblems.Conflict("Not enough records", error),
        VectorDatabaseErrorCodes.OperationBusy => LabProblems.Conflict("Another operation is running", error),
        VectorDatabaseErrorCodes.ProbesOutOfRange => LabProblems.Validation(StatusCodes.Status400BadRequest, InvalidRequestTitle, [error]),
        VectorDatabaseErrorCodes.DatabaseUnavailable => LabProblems.Upstream(StatusCodes.Status503ServiceUnavailable, "The database is not reachable", error),
        VectorDatabaseErrorCodes.DatabaseTimeout => LabProblems.Upstream(StatusCodes.Status504GatewayTimeout, "The database did not answer in time", error),
        VectorDatabaseErrorCodes.ServiceUnavailable => LabProblems.Upstream(StatusCodes.Status503ServiceUnavailable, "Ollama is not reachable", error),
        VectorDatabaseErrorCodes.ModelNotAvailable => LabProblems.Upstream(StatusCodes.Status503ServiceUnavailable, "The embedding model is not available", error),
        VectorDatabaseErrorCodes.Timeout => LabProblems.Upstream(StatusCodes.Status504GatewayTimeout, "Ollama did not answer in time", error),
        VectorDatabaseErrorCodes.InvalidResponse => LabProblems.Upstream(StatusCodes.Status502BadGateway, "Ollama returned invalid embeddings", error),
        VectorDatabaseErrorCodes.EmbeddingFailed => LabProblems.Upstream(StatusCodes.Status502BadGateway, "Ollama could not create the embeddings", error),
        _ => LabProblems.ServerError("Vector database request failed", new LabError(VectorDatabaseErrorCodes.Failed)),
    };
}
