using AiEngineeringLab.Api.Features.LanguageModelInference.Application;
using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;

namespace AiEngineeringLab.Tests.Unit.Features.LanguageModelInference.Application;

public sealed class LanguageModelInferenceValidatorTests
{
    private static LanguageModelInferenceRequest Greedy(string? text = "The sky is", int? maxNewTokens = 8) =>
        new(text, "greedy", null, null, maxNewTokens);

    private static LanguageModelInferenceRequest Sampling(double? temperature = 0.6, long? seed = 42, int? maxNewTokens = 8) =>
        new("The sky is", "sampling", temperature, seed, maxNewTokens);

    private static IReadOnlyList<string> Codes(LanguageModelInferenceRequest request) =>
        LanguageModelInferenceValidator.Validate(request).Errors.Select(error => error.Code).ToList();

    [Fact]
    public void Greedy_IgnoresTemperatureAndSeed()
    {
        var (input, errors) = LanguageModelInferenceValidator.Validate(new("The sky is", "greedy", 99, -5, 8));

        Assert.Empty(errors);
        Assert.Null(input!.Temperature);
        Assert.Null(input.Seed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n\t")]
    public void Text_IsRequired(string? text) => Assert.Equal(["TEXT_REQUIRED"], Codes(Greedy(text)));

    [Fact]
    public void Text_KeepsWhitespaceAndUnicodeExactly()
    {
        const string text = "  O céu é 🙂\n";
        var (input, _) = LanguageModelInferenceValidator.Validate(Greedy(text));

        Assert.Equal(text, input!.Text);
    }

    [Fact]
    public void Text_AllowsExactly300CodeUnits()
    {
        Assert.Empty(Codes(Greedy(new string('a', 300))));

        var error = Assert.Single(LanguageModelInferenceValidator.Validate(Greedy(new string('a', 301))).Errors);
        Assert.Equal("TEXT_TOO_LONG", error.Code);
        Assert.Equal(300, error.Parameters!["max"]);
    }

    [Fact]
    public void Text_RejectsALoneSurrogate() => Assert.Equal(["INVALID_TEXT"], Codes(Greedy("bad \uD83D text")));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Greedy")]
    [InlineData("beam")]
    public void Selection_MustBeGreedyOrSampling(string? selection) =>
        Assert.Contains("SELECTION_UNSUPPORTED", Codes(new("The sky is", selection, 0.6, 42, 8)));

    [Theory]
    [InlineData(0.1)]
    [InlineData(0.3)]
    [InlineData(0.30000000000000004)]
    [InlineData(1.0)]
    public void Temperature_AcceptsTenthsFrom0_1To1(double temperature) => Assert.Empty(Codes(Sampling(temperature)));

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    [InlineData(0.05)]
    [InlineData(0.25)]
    [InlineData(1.1)]
    [InlineData(double.NaN)]
    public void Temperature_RejectsOtherValues(double? temperature) =>
        Assert.Equal(["TEMPERATURE_OUT_OF_RANGE"], Codes(Sampling(temperature)));

    [Theory]
    [InlineData(0L)]
    [InlineData(2147483647L)]
    public void Seed_AcceptsTheRange(long seed) => Assert.Empty(Codes(Sampling(seed: seed)));

    [Theory]
    [InlineData(null)]
    [InlineData(-1L)]
    [InlineData(2147483648L)]
    public void Seed_RejectsOtherValues(long? seed) => Assert.Equal(["SEED_OUT_OF_RANGE"], Codes(Sampling(seed: seed)));

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(17)]
    public void MaxNewTokens_Is1To16(int? maxNewTokens)
    {
        Assert.Equal(["MAX_NEW_TOKENS_OUT_OF_RANGE"], Codes(Greedy(maxNewTokens: maxNewTokens)));
        Assert.Empty(Codes(Greedy(maxNewTokens: 1)));
        Assert.Empty(Codes(Greedy(maxNewTokens: 16)));
    }

    [Fact]
    public void ReportsEveryProblemAtOnce() =>
        Assert.Equal(
            ["TEXT_REQUIRED", "TEMPERATURE_OUT_OF_RANGE", "SEED_OUT_OF_RANGE", "MAX_NEW_TOKENS_OUT_OF_RANGE"],
            Codes(new("", "sampling", 5, -1, 0)));
}
