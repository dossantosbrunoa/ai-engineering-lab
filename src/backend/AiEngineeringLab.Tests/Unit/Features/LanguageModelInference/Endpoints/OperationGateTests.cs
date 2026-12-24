using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;

namespace AiEngineeringLab.Tests.Unit.Features.LanguageModelInference.Endpoints;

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
