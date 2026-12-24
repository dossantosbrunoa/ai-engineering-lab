using AiEngineeringLab.Api.Features.TokenEmbeddings.Endpoints;

namespace AiEngineeringLab.Tests.Unit.Features.TokenEmbeddings.Endpoints;

public sealed class OperationGateTests
{
    [Fact]
    public void Gate_IsReleasedWhenTheLeaseIsDisposed()
    {
        var gate = new OperationGate();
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
