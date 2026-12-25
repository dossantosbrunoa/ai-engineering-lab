namespace AiEngineeringLab.Application.Concurrency;

/// <summary>
/// Lets one operation run at a time. A second one does not wait: it gets no lease, and the caller answers at once. One API
/// process is enough for these local labs, so an in-process lock is used. Each derived class is a separate gate, for what
/// it protects: there is no lock shared by all the labs.
/// </summary>
public abstract class OperationGate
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
