using AiEngineeringLab.Api.Features.TextEmbeddings.Application;

namespace AiEngineeringLab.Tests.Unit.Features.TextEmbeddings.Application;

public sealed class TextEmbeddingsValidatorTests
{
    [Fact]
    public void ValidTexts_HaveNoErrors() =>
        Assert.Empty(TextEmbeddingsValidator.Validate(new("Cachorro", "  Dog 🐕 ")));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n\t")]
    public void MissingOrBlankText_IsRequired(string? text)
    {
        var errors = TextEmbeddingsValidator.Validate(new(text, text));

        Assert.Equal([("TEXT_REQUIRED", "textA"), ("TEXT_REQUIRED", "textB")], errors.Select(error => (error.Code, error.Field)));
    }

    [Fact]
    public void TextAtTheLimit_IsAccepted() =>
        Assert.Empty(TextEmbeddingsValidator.Validate(new(new string('a', 600), "b")));

    [Fact]
    public void TextAboveTheLimit_IsTooLong()
    {
        var error = Assert.Single(TextEmbeddingsValidator.Validate(new("a", new string('b', 601))));

        Assert.Equal("TEXT_TOO_LONG", error.Code);
        Assert.Equal("textB", error.Field);
        Assert.Equal(600, error.Parameters!["maxLength"]);
        Assert.Equal(601, error.Parameters["actual"]);
    }

    // Built from numbers inside the test: xUnit would replace a lone surrogate in InlineData with U+FFFD.
    [Theory]
    [InlineData(new[] { 'a', 0xD800 })] // A high surrogate at the end.
    [InlineData(new[] { 0xDC00, 'b' })] // A low surrogate alone.
    [InlineData(new[] { 0xDC00, 0xD800 })] // A pair in the wrong order.
    public void LoneSurrogate_IsInvalidText(int[] characters)
    {
        var text = new string(characters.Select(code => (char)code).ToArray());
        var error = Assert.Single(TextEmbeddingsValidator.Validate(new(text, "ok")));

        Assert.Equal(("INVALID_TEXT", "textA"), (error.Code, error.Field));
    }

    [Fact]
    public void SurrogatePair_IsValid() => Assert.False(TextEmbeddingsValidator.HasLoneSurrogate("😀 ok"));
}
