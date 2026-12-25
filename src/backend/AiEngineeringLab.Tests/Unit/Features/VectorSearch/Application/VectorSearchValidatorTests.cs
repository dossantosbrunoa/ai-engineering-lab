using AiEngineeringLab.Api.Features.VectorSearch.Application;
using AiEngineeringLab.Api.Features.VectorSearch.Endpoints;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Tests.Unit.Features.VectorSearch.Application;

public sealed class VectorSearchValidatorTests
{
    private static string[] Codes(IReadOnlyList<LabError> errors) => [.. errors.Select(error => error.Code)];

    private static SearchRequest Search(string? text = "solar energy", int? k = 5, string[]? methods = null, int? efSearch = null, int? probes = null) =>
        new(text, k, methods ?? ["exact"], efSearch, probes);

    [Fact]
    public void Search_KeepsTheTextAndChecksBlankLengthAndSurrogates()
    {
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(" text with spaces ")));
        Assert.Equal(["TEXT_REQUIRED"], Codes(VectorSearchValidator.ValidateSearch(Search(" \n"))));
        Assert.Equal(["TEXT_REQUIRED"], Codes(VectorSearchValidator.ValidateSearch(Search(null))));
        var tooLong = Assert.Single(VectorSearchValidator.ValidateSearch(Search(new string('x', 601))));
        Assert.Equal(("TEXT_TOO_LONG", "text"), (tooLong.Code, tooLong.Field));
        Assert.Equal(600, tooLong.Parameters!["maxLength"]);
        Assert.Equal(601, tooLong.Parameters!["actual"]);
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(new string('x', 600))));
        Assert.Equal(["INVALID_TEXT"], Codes(VectorSearchValidator.ValidateSearch(Search("a\uD800b"))));
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search("emoji 😀")));
        // A text error and a settings error are reported together.
        Assert.Equal(["TEXT_REQUIRED", "K_OUT_OF_RANGE"], Codes(VectorSearchValidator.ValidateSearch(Search("", k: 7))));
    }

    [Fact]
    public void Search_RequiresSearchEffortOfAtLeastK()
    {
        // Nothing is filtered out of the results (the search text is not stored), so K candidates are enough.
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(k: 20, methods: ["hnsw"], efSearch: 20)));
        var error = Assert.Single(VectorSearchValidator.ValidateSearch(Search(k: 20, methods: ["hnsw"], efSearch: 19)));
        Assert.Equal("SEARCH_EFFORT_OUT_OF_RANGE", error.Code);
        Assert.Equal(20, error.Parameters!["min"]);
        Assert.Equal(["SEARCH_EFFORT_OUT_OF_RANGE"], Codes(VectorSearchValidator.ValidateSearch(Search(methods: ["hnsw"], efSearch: 201))));
        // The search effort is not checked when HNSW is not requested.
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(k: 20, methods: ["exact"], efSearch: 1)));
    }

    [Fact]
    public void Search_DefaultSearchEffortIsRaisedToK()
    {
        Assert.Equal(40, VectorSearchValidator.EffectiveEfSearch(Search(k: 20, methods: ["hnsw"])));
        Assert.Equal(33, VectorSearchValidator.EffectiveEfSearch(Search(k: 20, methods: ["hnsw"], efSearch: 33)));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(50)]
    public void Search_RejectsKOutsideTheOfferedValues(int k)
    {
        Assert.Equal(["K_OUT_OF_RANGE"], Codes(VectorSearchValidator.ValidateSearch(Search(k: k))));
    }

    [Fact]
    public void Search_RejectsUnknownEmptyOrRepeatedMethods()
    {
        Assert.Equal(["INVALID_METHOD"], Codes(VectorSearchValidator.ValidateSearch(Search(methods: ["diskann"]))));
        Assert.Equal(["INVALID_METHOD"], Codes(VectorSearchValidator.ValidateSearch(Search(methods: []))));
        Assert.Equal(["INVALID_METHOD"], Codes(VectorSearchValidator.ValidateSearch(Search(methods: ["exact", "exact"]))));
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(methods: ["exact", "hnsw", "ivfflat"], probes: 3)));
        Assert.Equal(["PROBES_OUT_OF_RANGE"], Codes(VectorSearchValidator.ValidateSearch(Search(methods: ["ivfflat"], probes: 0))));
        // A first bound only; the search checks the lists of the actual index later (PostgreSQL tests).
        Assert.Empty(VectorSearchValidator.ValidateSearch(Search(methods: ["ivfflat"], probes: VectorSearchValidator.MaxIvfflatLists)));
        var tooMany = VectorSearchValidator.ValidateSearch(Search(methods: ["ivfflat"], probes: VectorSearchValidator.MaxIvfflatLists + 1));
        Assert.Equal(["PROBES_OUT_OF_RANGE"], Codes(tooMany));
        Assert.Equal(VectorSearchValidator.MaxIvfflatLists, tooMany[0].Parameters!["max"]);
    }
}
