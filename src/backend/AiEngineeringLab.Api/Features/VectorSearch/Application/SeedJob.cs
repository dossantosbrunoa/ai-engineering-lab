using System.Threading.Channels;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Endpoints;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application;

/// <summary>
/// Runs the loading of the sample passages in the background, inside the API process (ADR-009), so no HTTP request
/// waits for it: embedding every passage of the corpus on a CPU takes minutes, far beyond any request time limit. It
/// is a hosted service with a queue of one item, following Microsoft Learn's "Queued background tasks" pattern: the
/// start request puts the loading in the queue and answers at once; the service runs it in its own DI scope. One
/// loading at a time: it holds the <see cref="OperationGate"/> from start to end, so searches, index builds and
/// database preparation wait until it ends or is cancelled (and searches are not timed while Ollama keeps the CPU
/// busy).
/// The page follows it with <see cref="Progress"/>. The state lives only in memory: when the API stops, the loading
/// stops, and the committed batches stay in the database.
/// </summary>
public sealed class SeedJob(IServiceScopeFactory scopes, ILogger<SeedJob> logger) : BackgroundService
{
    private sealed record Work(SeedPlan Plan, IDisposable Lease, CancellationTokenSource Cancellation, TaskCompletionSource Done);

    // The operation gate already allows one loading at a time, so the queue never holds more than one.
    private readonly Channel<Work> queue = Channel.CreateBounded<Work>(1);
    private readonly Lock sync = new();
    private SeedProgress progress = SeedProgress.Idle;
    private CancellationTokenSource? cancellation;

    public SeedProgress Progress
    {
        get
        {
            lock (sync) return progress;
        }
    }

    /// <summary>The task of the current or last loading. Used by tests to wait for the end.</summary>
    public Task Completion { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Starts the loading of <paramref name="plan"/>. The caller has passed the checks of
    /// <see cref="SeedRunner.PrepareAsync"/> and owns <paramref name="lease"/>, which this loading releases
    /// when it ends: while it is held, no second loading can start.
    /// </summary>
    public SeedProgress Start(SeedPlan plan, IDisposable lease)
    {
        lock (sync)
        {
            var work = new Work(plan, lease, new CancellationTokenSource(), new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
            if (!queue.Writer.TryWrite(work))
            {
                // No loading will run to release the lease, so it is released here; otherwise every later operation
                // would get OPERATION_BUSY until the API restarts.
                lease.Dispose();
                work.Cancellation.Dispose();
                throw new InvalidOperationException("A loading is already queued.");
            }

            cancellation = work.Cancellation;
            var phase = plan.Missing.Count > 0 ? SeedPhases.Embedding : SeedPhases.Indexing;
            progress = new SeedProgress(true, plan.TargetSize, plan.Stored, phase, null, false, null);
            Completion = work.Done.Task;
            return progress;
        }
    }

    /// <summary>
    /// Asks the running loading to stop. The Ollama call or the index build in progress is cancelled; committed
    /// batches and built indexes stay.
    /// </summary>
    public SeedProgress Cancel()
    {
        lock (sync)
        {
            if (!progress.Running || cancellation is null) return progress;
            cancellation.Cancel();
            progress = progress with { CancelRequested = true };
            return progress;
        }
    }

    /// <summary>Runs the queued loadings, one at a time, until the API stops; stopping the API cancels the current one.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var work in queue.Reader.ReadAllAsync(stoppingToken))
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(work.Cancellation.Token, stoppingToken);
            await RunAsync(work.Plan, work.Lease, linked.Token);
            work.Done.TrySetResult();
        }
    }

    private void Update(Func<SeedProgress, SeedProgress> change)
    {
        lock (sync) progress = change(progress);
    }

    private async Task RunAsync(SeedPlan plan, IDisposable lease, CancellationToken cancellationToken)
    {
        LabError? error = null;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var runner = scope.ServiceProvider.GetRequiredService<SeedRunner>();
            error = await runner.RunAsync(
                plan,
                committed => Update(state => state with { Committed = committed }),
                method => Update(state => state with { Phase = SeedPhases.Indexing, IndexBuilding = method }),
                cancellationToken);
            if (error is not null) logger.LogWarning("The background loading stopped with {Code}", error.Code);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("The background loading was cancelled");
        }
        catch (Exception exception)
        {
            // Log only the kind of failure: a message could contain SQL or connection details.
            var code = DatabaseErrors.Classify(exception) ?? VectorSearchErrorCodes.Failed;
            logger.LogError("The background loading failed with {ExceptionType} ({Code})", exception.GetType().FullName, code);
            error = new LabError(code);
        }
        finally
        {
            lock (sync)
            {
                progress = progress with { Running = false, Phase = null, IndexBuilding = null, Error = error };
                cancellation?.Dispose();
                cancellation = null;
                // Released inside the lock: the page cannot see the end before the gate is free (Progress waits for
                // the lock), so a search right after it is not refused; and a new loading cannot start (Start waits
                // for the lock) until this one has finished updating its state.
                lease.Dispose();
            }
        }
    }
}
