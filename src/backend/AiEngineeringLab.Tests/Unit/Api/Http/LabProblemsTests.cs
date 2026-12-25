using AiEngineeringLab.Api.Http;
using AiEngineeringLab.Application.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AiEngineeringLab.Tests.Unit.Api.Http;

public sealed class LabProblemsTests
{
    private static readonly LabError Error = new("SOME_CODE");

    public static TheoryData<string, int, string> Kinds => new()
    {
        { nameof(LabProblems.Validation), 400, "validation" },
        { nameof(LabProblems.Upstream), 503, "upstream" },
        { nameof(LabProblems.Conflict), 409, "validation" },
        { nameof(LabProblems.Timeout), 504, "server" },
        { nameof(LabProblems.ServerError), 500, "server" },
    };

    [Theory]
    [MemberData(nameof(Kinds))]
    public void EachProblem_HasItsStatusAndType_AndTheErrors(string kind, int status, string type)
    {
        IResult result = kind switch
        {
            nameof(LabProblems.Validation) => LabProblems.Validation(status, "Title", [Error]),
            nameof(LabProblems.Upstream) => LabProblems.Upstream(status, "Title", Error),
            nameof(LabProblems.Conflict) => LabProblems.Conflict("Title", Error),
            nameof(LabProblems.Timeout) => LabProblems.Timeout("Title", Error),
            _ => LabProblems.ServerError("Title", Error),
        };

        var json = Assert.IsType<JsonHttpResult<LabProblem>>(result);
        Assert.Equal(status, json.StatusCode);
        Assert.Equal("application/problem+json", json.ContentType);
        var problem = json.Value!;
        Assert.Equal((status, "Title"), (problem.Status, problem.Title));
        Assert.EndsWith($"/errors/{type}", problem.Type);
        Assert.Equal(Error, Assert.Single(problem.Errors));
    }
}
