using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure.Ollama;

namespace AiEngineeringLab.Tests.Features.LanguageModelInference;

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
        Assert.Equal(("abc", " blue", "load", 2, 3), (result.Digest, result.Text, result.StopReason, result.TokenCount, result.PromptTokenCount));
        var token = Assert.Single(result.Tokens);
        Assert.Equal((" blue", -0.5), (token.Text, token.LogProbability));
        Assert.Equal([1, 2], token.Bytes);
        var candidate = Assert.Single(token.Candidates);
        Assert.Equal((" a", -1.5), (candidate.Text, candidate.LogProbability));
        Assert.Null(candidate.Bytes);
    }

    [Fact]
    public void DurationsAreConvertedFromNanoseconds()
    {
        var result = LanguageModelInferenceOllamaClient.ToResult(null, Answer() with { LoadDuration = null });

        Assert.Equal(2.5, result.TotalSeconds);
        Assert.Null(result.LoadSeconds);
    }

    [Fact]
    public void NoLogprobs_IsAnEmptyListOfTokens()
    {
        var result = LanguageModelInferenceOllamaClient.ToResult(null, Answer() with { Logprobs = null, EvalCount = null });

        Assert.Null(result.ErrorCode);
        Assert.Empty(result.Tokens);
        Assert.Null(result.TokenCount);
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
}
