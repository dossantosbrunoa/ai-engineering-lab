namespace AiEngineeringLab.Api.Features.HybridSearch.Application;

/// <summary>
/// Lets one loading, database preparation or search run at a time, so a search never reads a collection that a
/// loading is changing. A second request does not wait: it gets OPERATION_BUSY at once. One API process is enough for
/// this local lab, so an in-process lock is used instead of a database lock. It is separate from LAB-004's gate:
/// there is no lock shared between labs (LAB-005 specification, Concurrency).
/// </summary>
public sealed class OperationGate
{
    private readonly SemaphoreSlim semaphore = new(1, 1);

    /// <summary>Returns a lease to dispose when the operation ends, or null when another operation is running.</summary>
    public IDisposable? TryEnter() => semaphore.Wait(0) ? new Lease(semaphore) : null;

    private sealed class Lease(SemaphoreSlim semaphore) : IDisposable
    {
        private int disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) == 0) semaphore.Release();
        }
    }
}
