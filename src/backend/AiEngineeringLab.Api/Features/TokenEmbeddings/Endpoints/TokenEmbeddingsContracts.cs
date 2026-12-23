using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Endpoints;

/// <summary>Body of /tokenize: the two sentences, as typed.</summary>
public sealed record TokenizeRequest(string? TextA, string? TextB);

/// <summary>
/// Body of /compare-rows and /run-layers. The backend tokenizes both texts again and reads the tokens at these
/// positions; it never receives IDs or vectors from the browser.
/// </summary>
public sealed record SelectionRequest(string? TextA, string? TextB, int? PositionA, int? PositionB);

public sealed record TokenizeResponse(ModelIdentity Model, SentenceTokens A, SentenceTokens B, int MaxTokens);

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
    double MaxAbsDifference);

/// <summary>One state: 0 is the table row, n (1 to 8) the output of layer n.</summary>
public sealed record StateComparison(
    int State,
    double? Cosine,
    bool ExactlyIdentical,
    double MaxAbsDifference,
    double? ReferenceCosine);

public sealed record RunLayersResponse(
    ModelIdentity Model,
    TokenItem TokenA,
    TokenItem TokenB,
    TokenItem? Reference,
    IReadOnlyList<StateComparison> States);
