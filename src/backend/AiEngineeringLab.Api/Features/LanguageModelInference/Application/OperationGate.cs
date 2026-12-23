namespace AiEngineeringLab.Api.Features.LanguageModelInference.Application;

/// <summary>
/// Lets one generation run at a time (including the first model load in Ollama). A second request does not wait: it gets
/// OPERATION_BUSY at once. The same pattern as LAB-005 and LAB-007, in this slice's own copy: there is no lock shared between
/// labs (ADR-012).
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
