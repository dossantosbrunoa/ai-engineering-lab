using AiEngineeringLab.Api.Features.Tokenization.Application;
using AiEngineeringLab.Api.Features.Tokenization.Endpoints;

namespace AiEngineeringLab.Tests.Unit.Features.Tokenization.Application;

public sealed class TokenizationValidatorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingText_ReturnsTextRequired(string? text)
    {
        var errors = TokenizationValidator.Validate(new TokenizationRequest(text));

        var error = Assert.Single(errors);
        Assert.Equal("TEXT_REQUIRED", error.Code);
        Assert.Equal("text", error.Field);
    }

    [Fact]
    public void TextAtTheLimit_IsAccepted()
    {
        Assert.Equal(5_000, TokenizationValidator.MaxTextLength);
        Assert.Empty(TokenizationValidator.Validate(new TokenizationRequest(new string('a', TokenizationValidator.MaxTextLength))));
    }

    [Fact]
    public void TextAboveTheLimit_ReturnsTextTooLongWithParameters()
    {
        var errors = TokenizationValidator.Validate(new TokenizationRequest(new string('a', 5_001)));

        var error = Assert.Single(errors);
        Assert.Equal("TEXT_TOO_LONG", error.Code);
        Assert.Equal(5_000, error.Parameters!["max"]);
        Assert.Equal(5_001, error.Parameters!["actual"]);
    }

    // Built inside the test: xUnit stores and serializes test data as UTF-8, which replaces a lone
    // surrogate by U+FFFD, so the cases are selected by number.
    private static readonly string[] LoneSurrogates =
    [
        "a" + (char)0xD800 + "b", // lone high surrogate
        "a" + (char)0xDC00, // lone low surrogate
        ((char)0xD83D).ToString(), // half of an emoji
        "👋"[1] + "👋"[0].ToString(), // a pair in the wrong order
    ];

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void LoneSurrogate_ReturnsInvalidUnicode(int testCase)
    {
        var errors = TokenizationValidator.Validate(new TokenizationRequest(LoneSurrogates[testCase]));

        Assert.Equal("INVALID_UNICODE", Assert.Single(errors).Code);
    }

    [Fact]
    public void SurrogatePair_IsValid()
    {
        Assert.True(TokenizationValidator.IsWellFormedUtf16("👋🏽"));
    }
}
