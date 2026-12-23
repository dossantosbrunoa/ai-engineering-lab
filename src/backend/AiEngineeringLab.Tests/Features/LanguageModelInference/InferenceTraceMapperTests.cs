using AiEngineeringLab.Api.Features.LanguageModelInference.Application;
using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;
using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;
using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure.Ollama;

namespace AiEngineeringLab.Tests.Features.LanguageModelInference;

/// <summary>
/// Every trace here is invented for the test (synthetic data shaped like Ollama's documented answer). The numbers
/// are chosen to exercise the calculations; they are not observations of a model.
/// </summary>
public sealed class InferenceTraceMapperTests
{
    private static readonly InferenceInput Input = new("The sky is", "greedy", null, null, 2);

    private static readonly InferenceModel Model = new("qwen3:4b", "abc", "abc", true);

    private static OllamaTokenLogprob Token(string text, double probability, params OllamaTokenLogprob[] candidates) =>
        new(text, Math.Log(probability), System.Text.Encoding.UTF8.GetBytes(text).Select(b => (int)b).ToArray(), candidates);

    private static OllamaTokenLogprob Candidate(string text, double probability) => Token(text, probability);

    private static OllamaGenerateResponse Answer(params OllamaTokenLogprob[] steps) => new(
        "qwen3:4b",
        string.Concat(steps.Select(step => step.Token)),
        Done: true,
        DoneReason: "length",
        EvalCount: steps.Length,
        PromptEvalCount: 3,
        TotalDuration: 2_500_000_000,
        LoadDuration: 1_000_000,
        steps);

    private static LanguageModelInferenceResponse Map(OllamaGenerateResponse answer) =>
        InferenceTraceMapper.Map(Input, InferenceSettingsPolicy.Effective(Input), Model, answer)!;

    [Fact]
    public void ConvertsLogProbabilitiesAndComputesTheRemainder()
    {
        var step = Assert.Single(Map(Answer(Token(" blue", 0.5, Candidate(" blue", 0.5), Candidate(" a", 0.2), Candidate(" the", 0.1)))).Steps);

        Assert.Equal(0.5, step.Probability, 12);
        Assert.Equal([0.5, 0.2, 0.1], step.Candidates.Select(c => Math.Round(c.Probability, 12)));
        Assert.Equal(0.2, step.OtherProbability!.Value, 12);
        Assert.Equal(0, step.SelectedRank);
        Assert.Empty(step.Warnings);
    }

    [Fact]
    public void ChosenOutsideTheList_HasNoRankAndIsNotAddedToTheRemainder()
    {
        var step = Map(Answer(Token(" stuffed", 0.0169, Candidate(" friends", 0.24), Candidate(" toys", 0.14)))).Steps[0];

        Assert.Null(step.SelectedRank);
        Assert.Empty(step.Warnings);
        Assert.Equal(1 - 0.24 - 0.14, step.OtherProbability!.Value, 12);
    }

    [Fact]
    public void SameTextTwice_IsAmbiguousAndHasNoRank()
    {
        var step = Map(Answer(Token(" a", 0.3, Candidate(" a", 0.3), Candidate(" a", 0.3)))).Steps[0];

        Assert.Null(step.SelectedRank);
        Assert.Contains("ambiguousSelection", step.Warnings);
    }

    [Fact]
    public void SameTextWithOtherNumbers_IsAmbiguous()
    {
        var step = Map(Answer(Token(" a", 0.3, Candidate(" a", 0.4)))).Steps[0];

        Assert.Null(step.SelectedRank);
        Assert.Contains("ambiguousSelection", step.Warnings);
    }

    [Fact]
    public void ReplacementCharactersAndEmptyPieces_AreFlaggedAndKept()
    {
        var steps = Map(Answer(
            Token(" 東", 1.0, Candidate("\uFFFD", 0.5), Candidate("\uFFFD", 0.3)),
            Token("½", 0.9, Candidate("", 0.9)))).Steps;

        Assert.Equal(" 東", steps[0].Text);
        Assert.Contains("replacementCharacter", steps[0].Warnings);
        Assert.Contains("emptyPiece", steps[1].Warnings);
        Assert.Equal("", steps[1].Candidates[0].Text);
    }

    [Fact]
    public void TinyNegativeRemainder_IsClampedToZero()
    {
        var step = Map(Answer(Token("x", 0.6, Candidate("x", 0.6), Candidate("y", 0.4 + 5e-7)))).Steps[0];

        Assert.Equal(0, step.OtherProbability);
        Assert.DoesNotContain("invalidProbability", step.Warnings);
    }

    [Fact]
    public void CandidatesAboveOneInTotal_AreInvalid()
    {
        var step = Map(Answer(Token("x", 0.6, Candidate("x", 0.6), Candidate("y", 0.6)))).Steps[0];

        Assert.Null(step.OtherProbability);
        Assert.Contains("invalidProbability", step.Warnings);
    }

    [Fact]
    public void ProbabilityAboveOne_IsInvalid()
    {
        var step = Map(Answer(new OllamaTokenLogprob("x", 0.5, null, []))).Steps[0];

        Assert.Contains("invalidProbability", step.Warnings);
    }

    [Fact]
    public void CountDifferentFromSteps_IsATraceWarning()
    {
        var answer = Answer(Token("a", 0.5, Candidate("a", 0.5))) with { EvalCount = 3 };

        Assert.Equal(["countMismatch"], Map(answer).TraceWarnings);
        Assert.Empty(Map(Answer(Token("a", 0.5, Candidate("a", 0.5)))).TraceWarnings);
    }

    [Fact]
    public void NoLogprobs_IsAnEmptyTrace()
    {
        var result = Map(Answer() with { Logprobs = null, EvalCount = null, DoneReason = "stop" });

        Assert.Empty(result.Steps);
        Assert.Empty(result.TraceWarnings);
        Assert.Equal("stop", result.StopReason);
    }

    [Theory]
    [InlineData("length", "length")]
    [InlineData("stop", "stop")]
    [InlineData("load", "unknown")]
    [InlineData(null, "unknown")]
    public void StopReason_IsMappedWithoutGuessing(string? reported, string expected)
    {
        var result = Map(Answer() with { DoneReason = reported });

        Assert.Equal(expected, result.StopReason);
        Assert.Equal(reported, result.ReportedStopReason);
    }

    [Fact]
    public void DurationsAreConvertedFromNanoseconds()
    {
        var result = Map(Answer());

        Assert.Equal(2.5, result.TotalDurationSeconds);
        Assert.Equal(0.001, result.LoadDurationSeconds);
        Assert.Null(InferenceTraceMapper.ToSeconds(null));
    }

    [Fact]
    public void MissingRequiredFields_AreInvalid()
    {
        Assert.Null(InferenceTraceMapper.Map(Input, InferenceSettingsPolicy.Effective(Input), Model, Answer() with { Done = false }));
        Assert.Null(InferenceTraceMapper.Map(Input, InferenceSettingsPolicy.Effective(Input), Model, Answer() with { Response = null }));
        Assert.Null(InferenceTraceMapper.Map(Input, InferenceSettingsPolicy.Effective(Input), Model,
            Answer(new OllamaTokenLogprob(null, -1, null, []))));
        Assert.Null(InferenceTraceMapper.Map(Input, InferenceSettingsPolicy.Effective(Input), Model,
            Answer(new OllamaTokenLogprob("a", null, null, []))));
    }
}
