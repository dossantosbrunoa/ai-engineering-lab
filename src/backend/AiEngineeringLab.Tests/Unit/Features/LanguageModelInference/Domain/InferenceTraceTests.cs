using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.LanguageModelInference.Domain;

/// <summary>Every trace here is invented for the test; none is an observation of a model.</summary>
public sealed class InferenceTraceTests
{
    private static readonly InferenceStep Step = InferenceStep.From(0, new ReportedToken("x", null, Math.Log(0.5)), []);

    private static InferenceTrace Trace(int? tokenCount, int steps, string? stopReason = null) =>
        new("x", [.. Enumerable.Repeat(Step, steps)], stopReason, tokenCount, null, null, null);

    [Fact]
    public void CountDifferentFromSteps_IsATraceWarning()
    {
        Assert.Equal(["countMismatch"], Trace(3, 1).Warnings);
        Assert.Empty(Trace(1, 1).Warnings);
        Assert.Empty(Trace(null, 0).Warnings);
    }

    [Theory]
    [InlineData("length", "length")]
    [InlineData("stop", "stop")]
    [InlineData("load", "unknown")]
    [InlineData(null, "unknown")]
    public void StopReason_IsNeverGuessed(string? reported, string expected) =>
        Assert.Equal(expected, Trace(0, 0, reported).StopReason);
}
