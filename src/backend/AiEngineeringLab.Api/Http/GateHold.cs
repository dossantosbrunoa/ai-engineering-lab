namespace AiEngineeringLab.Api.Http;

/// <summary>An operation gate's lease for one request: released at the end of the request unless taken.</summary>
public sealed class GateHold(IDisposable? lease) : IDisposable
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
