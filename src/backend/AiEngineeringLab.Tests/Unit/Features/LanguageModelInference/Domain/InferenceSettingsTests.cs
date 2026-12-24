using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.LanguageModelInference.Domain;

public sealed class InferenceSettingsTests
{
    [Fact]
    public void For_Greedy_IsTemperatureZeroWithTheFixedSeed() =>
        Assert.Equal(
            new InferenceSettings(
                Temperature: 0, Seed: 42, MaxNewTokens: 12, TopLogprobs: 5, TopK: 20, TopP: 0.95, MinP: 0, RepeatPenalty: 1, ContextLength: 4096),
            InferenceSettings.For(new InferenceInput("text", InferenceInput.Greedy, null, null, 12)));

    [Fact]
    public void For_Sampling_UsesTheLearnersTemperatureAndSeed_AndTheSameFixedOptions()
    {
        var greedy = InferenceSettings.For(new InferenceInput("text", InferenceInput.Greedy, null, null, 12));

        var sampling = InferenceSettings.For(new InferenceInput("text", InferenceInput.Sampling, 0.7, 0, 12));

        Assert.Equal(greedy with { Temperature = 0.7, Seed = 0 }, sampling);
    }
}
