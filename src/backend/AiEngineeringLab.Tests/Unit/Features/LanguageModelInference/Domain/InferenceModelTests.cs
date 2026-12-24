using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.LanguageModelInference.Domain;

public sealed class InferenceModelTests
{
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
