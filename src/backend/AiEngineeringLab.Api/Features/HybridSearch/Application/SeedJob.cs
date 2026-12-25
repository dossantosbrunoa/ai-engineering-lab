using System.Threading.Channels;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Api.Features.HybridSearch.Endpoints;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application;

/// <summary>
/// Runs the loading of the sample passages in the background, inside the API process (ADR-009), so no HTTP request
/// waits for it. A copy of LAB-004's job without the index phase: a hosted service with a queue of one item
/// (Microsoft Learn's "Queued background tasks" pattern). It holds this lab's <see cref="OperationGate"/> from start to
/// end, so searches and database preparation wait until it ends or is cancelled. The state lives only in memory: when
/// the API stops, the loading stops, and the committed batches stay in the database.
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
    /// when it ends.
    /// </summary>
    public SeedProgress Start(SeedPlan plan, IDisposable lease)
    {
        lock (sync)
        {
            var work = new Work(plan, lease, new CancellationTokenSource(), new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
            if (!queue.Writer.TryWrite(work))
            {
                // No loading will run to release the lease, so it is released here.
                lease.Dispose();
                work.Cancellation.Dispose();
                throw new InvalidOperationException("A loading is already queued.");
            }

            cancellation = work.Cancellation;
            progress = new SeedProgress(true, plan.Corpus.Passages.Count, plan.Stored, false, null);
            Completion = work.Done.Task;
            return progress;
        }
    }

    /// <summary>Asks the running loading to stop. The Ollama call in progress is cancelled; committed batches stay.</summary>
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

    private async Task RunAsync(SeedPlan plan, IDisposable lease, CancellationToken cancellationToken)
    {
        LabError? error = null;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var runner = scope.ServiceProvider.GetRequiredService<SeedRunner>();
            error = await runner.RunAsync(
                plan,
                committed =>
                {
                    lock (sync) progress = progress with { Committed = committed };
                },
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
            var code = DatabaseErrors.Classify(exception) ?? HybridSearchErrorCodes.Failed;
            logger.LogError("The background loading failed with {ExceptionType} ({Code})", exception.GetType().FullName, code);
            error = new LabError(code);
        }
        finally
        {
            lock (sync)
            {
                progress = progress with { Running = false, Error = error };
                cancellation?.Dispose();
                cancellation = null;
                // Released inside the lock: the page cannot see the end before the gate is free.
                lease.Dispose();
            }
        }
    }
}
