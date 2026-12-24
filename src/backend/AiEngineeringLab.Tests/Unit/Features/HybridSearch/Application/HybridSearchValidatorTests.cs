using AiEngineeringLab.Api.Features.HybridSearch.Application;
using AiEngineeringLab.Api.Features.HybridSearch.Endpoints;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Application;

public sealed class HybridSearchValidatorTests
{
    [Fact]
    public void Validation_ChecksTextAndK()
    {
        Assert.Equal(["TEXT_REQUIRED", "K_OUT_OF_RANGE"], HybridSearchValidator.ValidateSearch(new SearchRequest("  ", 20)).Select(error => error.Code));
        Assert.Equal(["TEXT_TOO_LONG"], HybridSearchValidator.ValidateSearch(new SearchRequest(new string('a', 601), 5)).Select(error => error.Code));
        Assert.Equal(["INVALID_TEXT"], HybridSearchValidator.ValidateSearch(new SearchRequest("a\uD800", 10)).Select(error => error.Code));
        Assert.Empty(HybridSearchValidator.ValidateSearch(new SearchRequest("!!!", 10)));
    }
}
