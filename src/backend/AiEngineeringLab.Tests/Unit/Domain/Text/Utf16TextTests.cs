using AiEngineeringLab.Domain.Text;

namespace AiEngineeringLab.Tests.Unit.Domain.Text;

public sealed class Utf16TextTests
{
    // Built from code units: a lone surrogate is not valid text for an InlineData value.
    public static TheoryData<int[], bool> Surrogates => new()
    {
        { [], false },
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
    public void HasLoneSurrogate_FindsHalfOfAPair(int[] codeUnits, bool expected) =>
        Assert.Equal(expected, Utf16Text.HasLoneSurrogate(string.Concat(codeUnits.Select(unit => (char)unit))));
}
