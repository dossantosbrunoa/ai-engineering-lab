using AiEngineeringLab.Application.UseCases.TokenEmbeddings;
using AiEngineeringLab.Domain.TokenEmbeddings;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings;

/// <summary>Body of /tokenize: the two sentences, as typed.</summary>
public sealed record TokenizeRequest(string? TextA, string? TextB)
{
    public TokenizeInput ToInput() => new(TextA, TextB);
}

/// <summary>
/// Body of /compare-rows and /run-layers. The backend tokenizes both texts again and reads the tokens at these
/// positions; it never receives IDs or vectors from the browser.
/// </summary>
public sealed record SelectionRequest(string? TextA, string? TextB, int? PositionA, int? PositionB)
{
    public SelectionInput ToInput() => new(TextA, TextB, PositionA, PositionB);
}

public sealed record TokenizeResponse(ModelIdentity Model, SentenceTokens A, SentenceTokens B, int MaxTokens)
{
    public static TokenizeResponse From(TokenizeResult result) => new(result.Model, result.A, result.B, SentenceTokens.MaxTokens);
}

public sealed record CompareRowsResponse(
    ModelIdentity Model,
    TokenItem TokenA,
    TokenItem TokenB,
    IReadOnlyList<float> PreviewA,
    IReadOnlyList<float> PreviewB,
    IReadOnlyList<float> TailA,
    IReadOnlyList<float> TailB,
    double? Cosine,
    bool ZeroVector,
    bool ExactlyIdentical,
    double MaxAbsDifference)
{
    /// <summary>Numbers of each table row shown in the comparison of table rows.</summary>
    private const int PreviewLength = 8;

    /// <summary>Last numbers of each table row, shown after the preview so both ends of the row are visible.</summary>
    private const int TailLength = 3;

    public static CompareRowsResponse From(CompareRowsResult result) => new(
        result.Model,
        result.TokenA,
        result.TokenB,
        result.RowA[..PreviewLength],
        result.RowB[..PreviewLength],
        result.RowA[^TailLength..],
        result.RowB[^TailLength..],
        result.Comparison.Cosine,
        result.Comparison.ZeroVector,
        result.Comparison.ExactlyIdentical,
        result.Comparison.MaxAbsDifference);
}

public sealed record RunLayersResponse(
    ModelIdentity Model,
    TokenItem TokenA,
    TokenItem TokenB,
    TokenItem? Reference,
    IReadOnlyList<StateComparison> States)
{
    public static RunLayersResponse From(RunLayersResult result) =>
        new(result.Model, result.TokenA, result.TokenB, result.Reference, result.States);
}
