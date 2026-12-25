using AiEngineeringLab.Api.Features.HybridSearch.Endpoints;
using AiEngineeringLab.Api.Http;
using AiEngineeringLab.Application.Errors;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Endpoints;

public sealed class HybridSearchEndpointsTests
{
    /// <summary>The codes are written out, because they are public: the page translates them.</summary>
    [Theory]
    [InlineData("DATABASE_NOT_PREPARED", 409, "validation")]
    [InlineData("CORPUS_MISSING", 409, "validation")]
    [InlineData("CORPUS_INVALID", 409, "validation")]
    [InlineData("CORPUS_MISMATCH", 409, "validation")]
    [InlineData("EMBEDDING_MODEL_CHANGED", 409, "validation")]
    [InlineData("OPERATION_BUSY", 409, "validation")]
    [InlineData("COLLECTION_INCOMPLETE", 409, "validation")]
    [InlineData("DATABASE_UNAVAILABLE", 503, "upstream")]
    [InlineData("DATABASE_TIMEOUT", 504, "upstream")]
    [InlineData("EMBEDDING_SERVICE_UNAVAILABLE", 503, "upstream")]
    [InlineData("EMBEDDING_MODEL_NOT_AVAILABLE", 503, "upstream")]
    [InlineData("EMBEDDING_TIMEOUT", 504, "upstream")]
    [InlineData("INVALID_EMBEDDING_RESPONSE", 502, "upstream")]
    [InlineData("EMBEDDING_FAILED", 502, "upstream")]
    [InlineData("HYBRID_SEARCH_FAILED", 500, "server")]
    public void EachErrorCode_HasItsStatusAndType(string code, int status, string type)
    {
        var problem = Assert.IsType<JsonHttpResult<LabProblem>>(HybridSearchEndpoints.Problem(new LabError(code))).Value!;

        Assert.Equal((status, code), (problem.Status, Assert.Single(problem.Errors).Code));
        Assert.EndsWith($"/errors/{type}", problem.Type);
    }

    [Fact]
    public void AnUnknownCode_IsTheGeneralFailureOfTheLab()
    {
        var problem = Assert.IsType<JsonHttpResult<LabProblem>>(HybridSearchEndpoints.Problem(new LabError("SOMETHING_ELSE"))).Value!;

        Assert.Equal((500, "HYBRID_SEARCH_FAILED"), (problem.Status, Assert.Single(problem.Errors).Code));
    }
}
