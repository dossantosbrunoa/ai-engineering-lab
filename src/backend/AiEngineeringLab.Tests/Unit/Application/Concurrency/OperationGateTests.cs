using AiEngineeringLab.Application.Concurrency;

namespace AiEngineeringLab.Tests.Unit.Application.Concurrency;

public sealed class OperationGateTests
{
    private sealed class TestGate : OperationGate;

    [Fact]
    public void Gate_IsReleasedWhenTheLeaseIsDisposed()
    {
        var gate = new TestGate();
        var first = gate.TryEnter();
        Assert.NotNull(first);
        Assert.Null(gate.TryEnter());
        first.Dispose();
        first.Dispose();
        using var second = gate.TryEnter();
        Assert.NotNull(second);
        Assert.Null(gate.TryEnter());
    }
}
