using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure.Ollama;

namespace AiEngineeringLab.Tests.Unit.Features.LanguageModelInference.Infrastructure.Ollama;

/// <summary>How the client checks and converts Ollama's answer. The answers are invented for the tests.</summary>
public sealed class LanguageModelInferenceOllamaClientTests
{
    private static OllamaGenerateResponse Answer(params OllamaTokenLogprob[] tokens) => new(
        "qwen3:4b", " blue", Done: true, DoneReason: "load", EvalCount: 2, PromptEvalCount: 3,
        TotalDuration: 2_500_000_000, LoadDuration: 1_000_000, tokens);

    [Fact]
    public void AnswerIsConvertedWithoutChangingTheReportedValues()
    {
        var result = LanguageModelInferenceOllamaClient.ToResult("abc", Answer(new OllamaTokenLogprob(" blue", -0.5, [1, 2],
            [new OllamaTokenLogprob(" a", -1.5, null, null)])));

        Assert.Null(result.ErrorCode);
        var trace = result.Trace!;
        Assert.Equal(("abc", " blue", "load", 2, 3), (result.Digest, trace.Text, trace.ReportedStopReason, trace.TokenCount, trace.PromptTokenCount));
        var step = Assert.Single(trace.Steps);
        Assert.Equal((" blue", -0.5), (step.Text, step.LogProbability));
        Assert.Equal([1, 2], step.Bytes);
        var candidate = Assert.Single(step.Candidates);
        Assert.Equal((" a", -1.5), (candidate.Text, candidate.LogProbability));
        Assert.Null(candidate.Bytes);
    }

    [Fact]
    public void DurationsAreConvertedFromNanoseconds()
    {
        var result = LanguageModelInferenceOllamaClient.ToResult(null, Answer() with { LoadDuration = null });

        Assert.Equal(2.5, result.Trace!.TotalSeconds);
        Assert.Null(result.Trace.LoadSeconds);
    }

    [Fact]
    public void NoLogprobs_IsAnEmptyListOfSteps()
    {
        var result = LanguageModelInferenceOllamaClient.ToResult(null, Answer() with { Logprobs = null, EvalCount = null });

        Assert.Null(result.ErrorCode);
        Assert.Empty(result.Trace!.Steps);
        Assert.Null(result.Trace.TokenCount);
    }

    [Fact]
    public void MissingRequiredFields_AreInvalid()
    {
        OllamaGenerateResponse[] answers =
        [
            Answer() with { Done = false },
            Answer() with { Done = null },
            Answer() with { Response = null },
            Answer(new OllamaTokenLogprob(null, -1, null, [])),
            Answer(new OllamaTokenLogprob("a", null, null, [])),
            Answer(new OllamaTokenLogprob("a", -1, null, [new OllamaTokenLogprob(null, -1, null, null)])),
            Answer(new OllamaTokenLogprob("a", -1, null, [new OllamaTokenLogprob("a", null, null, null)])),
        ];

        Assert.All(answers, answer =>
            Assert.Equal("INVALID_INFERENCE_RESPONSE", LanguageModelInferenceOllamaClient.ToResult("abc", answer).ErrorCode));
    }

    [Theory]
    [InlineData(800)] // exp(800) is larger than any double.
    [InlineData(double.PositiveInfinity)] // How .NET reads a JSON number such as 1e999.
    [InlineData(double.NegativeInfinity)]
    public void ALogProbabilityWithoutAFiniteProbability_IsInvalid(double logprob)
    {
        var chosen = Answer(new OllamaTokenLogprob("a", logprob, null, []));
        var candidate = Answer(new OllamaTokenLogprob("a", -1, null, [new OllamaTokenLogprob("b", logprob, null, null)]));

        Assert.All([chosen, candidate], answer =>
            Assert.Equal("INVALID_INFERENCE_RESPONSE", LanguageModelInferenceOllamaClient.ToResult("abc", answer).ErrorCode));
    }

    [Fact]
    public void AFiniteProbabilityAboveOne_IsKeptWithAWarning()
    {
        var result = LanguageModelInferenceOllamaClient.ToResult("abc", Answer(new OllamaTokenLogprob("a", 1, null, [])));

        Assert.Null(result.ErrorCode);
        Assert.Contains("invalidProbability", Assert.Single(result.Trace!.Steps).Warnings);
    }
}
