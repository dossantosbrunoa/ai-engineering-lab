using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

public static class SearchRunBuilder
{
    /// <summary>A search that found these records, in this order.</summary>
    public static SearchRun Run(string method, params long[] ids) =>
        new(method, SearchRun.OtherPlan, [.. ids.Select((id, index) => new Neighbor(id, "seed", "text", null, index * 0.1))], []);
}
