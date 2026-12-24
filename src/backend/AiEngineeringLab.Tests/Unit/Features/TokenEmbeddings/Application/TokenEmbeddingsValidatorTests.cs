using AiEngineeringLab.Api.Features.TokenEmbeddings.Application;

namespace AiEngineeringLab.Tests.Unit.Features.TokenEmbeddings.Application;

public sealed class TokenEmbeddingsValidatorTests
{
    [Fact]
    public void ValidateTexts_ReportsEachSentence()
    {
        var codes = TokenEmbeddingsValidator.ValidateTexts(null, new string('a', TokenEmbeddingsValidator.MaxTextLength + 1));

        Assert.Equal(["TEXT_REQUIRED", "TEXT_TOO_LONG"], codes.Select(error => error.Code));
        Assert.Equal(["textA", "textB"], codes.Select(error => error.Field));
        Assert.Equal(TokenEmbeddingsValidator.MaxTextLength + 1, codes[1].Parameters!["actual"]);
        Assert.Empty(TokenEmbeddingsValidator.ValidateTexts("a", new string('a', TokenEmbeddingsValidator.MaxTextLength)));
        Assert.Equal(["TEXT_REQUIRED"], TokenEmbeddingsValidator.ValidateTexts("", "b").Select(error => error.Code));
    }
}
