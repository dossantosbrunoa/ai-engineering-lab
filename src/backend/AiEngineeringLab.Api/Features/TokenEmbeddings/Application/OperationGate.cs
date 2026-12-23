namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Application;

/// <summary>
/// Lets one Run layers request (including the first model load) run at a time. A second request does not wait: it gets
/// OPERATION_BUSY at once. The same pattern as LAB-005's gate, in this slice's own copy: there is no lock shared between
/// labs (ADR-010).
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
