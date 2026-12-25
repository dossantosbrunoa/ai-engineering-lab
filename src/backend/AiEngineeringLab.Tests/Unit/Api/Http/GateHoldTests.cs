using AiEngineeringLab.Api.Http;

namespace AiEngineeringLab.Tests.Unit.Api.Http;

public sealed class GateHoldTests
{
    private sealed class CountingLease : IDisposable
    {
        public int Disposed { get; private set; }

        public void Dispose() => Disposed++;
    }

    [Fact]
    public void TheLease_IsReleasedAtTheEndOfTheRequest()
    {
        var lease = new CountingLease();

        using (var hold = new GateHold(lease)) Assert.True(hold.Held);

        Assert.Equal(1, lease.Disposed);
    }

    [Fact]
    public void ATakenLease_IsNoLongerReleasedByTheRequest()
    {
        var lease = new CountingLease();

        using (var hold = new GateHold(lease))
        {
            Assert.Same(lease, hold.Take());
            Assert.False(hold.Held);
            Assert.Throws<InvalidOperationException>(hold.Take);
        }

        Assert.Equal(0, lease.Disposed);
    }

    [Fact]
    public void ABusyGate_IsNotHeld()
    {
        using var hold = new GateHold(null);

        Assert.False(hold.Held);
    }
}
