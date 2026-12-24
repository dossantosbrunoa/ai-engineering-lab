using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

namespace AiEngineeringLab.Tests.Features.LanguageModelInference;

/// <summary>
/// Every trace here is invented for the test (synthetic data shaped like the tokens Ollama reports). The numbers
/// are chosen to exercise the calculations; they are not observations of a model.
/// </summary>
public sealed class InferenceStepTests
{
    private static ReportedToken Candidate(string text, double probability) =>
        new(text, System.Text.Encoding.UTF8.GetBytes(text).Select(b => (int)b).ToArray(), Math.Log(probability));

    /// <summary>The step that chose this text with this probability.</summary>
    private static InferenceStep Step(string text, double probability, params ReportedToken[] candidates) =>
        InferenceStep.From(0, Candidate(text, probability), candidates);

    private static InferenceTrace Trace(int? tokenCount, int steps, string? stopReason = null) =>
        new("x", [.. Enumerable.Repeat(Step("x", 0.5), steps)], stopReason, tokenCount, null, null, null);

    [Fact]
    public void ConvertsLogProbabilitiesAndComputesTheRemainder()
    {
        var step = Step(" blue", 0.5, Candidate(" blue", 0.5), Candidate(" a", 0.2), Candidate(" the", 0.1));

        Assert.Equal(0.5, step.Probability, 12);
        Assert.Equal([0.5, 0.2, 0.1], step.Candidates.Select(c => Math.Round(c.Probability, 12)));
        Assert.Equal(0.2, step.OtherProbability!.Value, 12);
        Assert.Equal(0, step.SelectedRank);
        Assert.Empty(step.Warnings);
    }

    [Fact]
    public void ChosenOutsideTheList_HasNoRankAndIsNotAddedToTheRemainder()
    {
        var step = Step(" stuffed", 0.0169, Candidate(" friends", 0.24), Candidate(" toys", 0.14));

        Assert.Null(step.SelectedRank);
        Assert.Empty(step.Warnings);
        Assert.Equal(1 - 0.24 - 0.14, step.OtherProbability!.Value, 12);
    }

    [Fact]
    public void SameTextTwice_IsAmbiguousAndHasNoRank()
    {
        var step = Step(" a", 0.3, Candidate(" a", 0.3), Candidate(" a", 0.3));

        Assert.Null(step.SelectedRank);
        Assert.Contains("ambiguousSelection", step.Warnings);
    }

    [Fact]
    public void SameTextWithOtherNumbers_IsAmbiguous()
    {
        var step = Step(" a", 0.3, Candidate(" a", 0.4));

        Assert.Null(step.SelectedRank);
        Assert.Contains("ambiguousSelection", step.Warnings);
    }

    [Fact]
    public void ReplacementCharactersAndEmptyPieces_AreFlaggedAndKept()
    {
        InferenceStep[] steps =
        [
            Step(" 東", 1.0, Candidate("\uFFFD", 0.5), Candidate("\uFFFD", 0.3)),
            Step("½", 0.9, Candidate("", 0.9)),
        ];

        Assert.Equal(" 東", steps[0].Text);
        Assert.Contains("replacementCharacter", steps[0].Warnings);
        Assert.Contains("emptyPiece", steps[1].Warnings);
        Assert.Equal("", steps[1].Candidates[0].Text);
    }

    [Fact]
    public void TinyNegativeRemainder_IsClampedToZero()
    {
        var step = Step("x", 0.6, Candidate("x", 0.6), Candidate("y", 0.4 + 5e-7));

        Assert.Equal(0, step.OtherProbability);
        Assert.DoesNotContain("invalidProbability", step.Warnings);
    }

    [Fact]
    public void CandidatesAboveOneInTotal_AreInvalid()
    {
        var step = Step("x", 0.6, Candidate("x", 0.6), Candidate("y", 0.6));

        Assert.Null(step.OtherProbability);
        Assert.Contains("invalidProbability", step.Warnings);
    }

    [Fact]
    public void ProbabilityAboveOne_IsInvalid()
    {
        var step = InferenceStep.From(0, new ReportedToken("x", null, 0.5), []);

        Assert.Contains("invalidProbability", step.Warnings);
    }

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

    [Theory]
    [InlineData("abc", "abc", true)]
    [InlineData("sha256:ABC", " abc ", true)]
    [InlineData("abd", "abc", false)]
    [InlineData(null, "abc", false)]
    [InlineData("abc", "", false)]
    [InlineData("abc", null, false)]
    public void Model_IsValidated_OnlyWithTheEvaluatedDigest(string? installed, string? evaluated, bool validated) =>
        Assert.Equal(validated, InferenceModel.For("m", installed, evaluated).Validated);
}
