using AiEngineeringLab.Application.UseCases.HybridSearch;
using AiEngineeringLab.Domain.Text;

namespace AiEngineeringLab.Tests.Unit.Application.UseCases.HybridSearch;

public sealed class SearchTextRulesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\n")]
    public void Violation_OfAMissingOrBlankText(string? text) =>
        Assert.Equal("TEXT_REQUIRED", SearchTextRules.Violation(text));

    [Fact]
    public void Violation_OfTheLengthLimit()
    {
        Assert.Null(SearchTextRules.Violation(new string('a', 600)));
        Assert.Equal("TEXT_TOO_LONG", SearchTextRules.Violation(new string('a', 601)));
        // An emoji counts as two UTF-16 code units.
        Assert.Equal("TEXT_TOO_LONG", SearchTextRules.Violation(new string('a', 599) + "😀"));
    }

    // Built from code units: a lone surrogate is not valid text for an InlineData value.
    public static TheoryData<int[], bool> Surrogates => new()
    {
        { [0x61, 0xD83D, 0xDE00, 0x62], false }, // a whole pair
        { [0xD83D, 0xDE00, 0xD83D, 0xDE00], false },
        { [0x61, 0xD83D], true }, // the first half at the end
        { [0xD83D, 0x61], true },
        { [0xDE00, 0x61], true }, // the second half alone
        { [0xDE00, 0xD83D], true }, // both halves in the wrong order
        { [0xD83D, 0xDE00, 0xDE00], true },
    };

    [Theory]
    [MemberData(nameof(Surrogates))]
    public void LoneSurrogates_AreFoundAndMakeTheTextInvalid(int[] codeUnits, bool expected)
    {
        var text = string.Concat(codeUnits.Select(unit => (char)unit));

        Assert.Equal(expected, Utf16Text.HasLoneSurrogate(text));
        Assert.Equal(expected ? "INVALID_TEXT" : null, SearchTextRules.Violation(text));
    }
}
