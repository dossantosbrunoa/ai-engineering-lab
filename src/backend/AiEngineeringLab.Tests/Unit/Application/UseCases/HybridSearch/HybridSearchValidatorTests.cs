using AiEngineeringLab.Api.Features.HybridSearch;
using AiEngineeringLab.Application.UseCases.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Application.UseCases.HybridSearch;

public sealed class HybridSearchValidatorTests
{
    [Fact]
    public void Validation_ChecksTextAndK()
    {
        Assert.Equal(["TEXT_REQUIRED", "K_OUT_OF_RANGE"], HybridSearchValidator.ValidateSearch(new SearchInput("  ", 20)).Select(error => error.Code));
        Assert.Equal(["TEXT_TOO_LONG"], HybridSearchValidator.ValidateSearch(new SearchInput(new string('a', 601), 5)).Select(error => error.Code));
        Assert.Equal(["INVALID_TEXT"], HybridSearchValidator.ValidateSearch(new SearchInput("a\uD800", 10)).Select(error => error.Code));
        Assert.Empty(HybridSearchValidator.ValidateSearch(new SearchInput("!!!", 10)));
    }
}
