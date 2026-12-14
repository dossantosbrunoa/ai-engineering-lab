namespace AiEngineeringLab.Api.Features.TokenEmbeddings;

/// <summary>Body of /tokenize: the two sentences, as typed.</summary>
public sealed record TokenizeRequest(string? TextA, string? TextB);

/// <summary>
/// Body of /compare-rows and /run-layers. The backend tokenizes both texts again and reads the tokens at these
/// positions; it never receives IDs or vectors from the browser.
/// </summary>
public sealed record SelectionRequest(string? TextA, string? TextB, int? PositionA, int? PositionB);

/// <summary>Which model produced the result, and how much of it runs (8 of 28 layers).</summary>
public sealed record ModelIdentity(string Name, string Revision, int LayersRun, int LayersTotal, int Dimension);

/// <summary>
/// One token. Value is the token's slice of the normalized text, or null when the token holds only part of a
/// character (the same rule as LAB-006).
/// </summary>
public sealed record TokenItem(int Position, int Id, string? Value);

/// <summary>A sentence after NFC normalization (the text the token offsets refer to) and its tokens.</summary>
public sealed record SentenceTokens(string Text, IReadOnlyList<TokenItem> Tokens);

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

public static class TokenEmbeddingsLimits
{
    /// <summary>Raw text bound per sentence, checked before tokenization (UTF-16 code units).</summary>
    public const int MaxTextLength = 400;

    /// <summary>Token bound per sentence, checked after tokenization. The input is never truncated.</summary>
    public const int MaxTokens = 32;

    /// <summary>Numbers of each table row shown in the comparison of table rows.</summary>
    public const int PreviewLength = 8;

    /// <summary>Last numbers of each table row, shown after the preview so both ends of the row are visible.</summary>
    public const int TailLength = 3;

    public const long MaxRequestBodyBytes = 1024 * 1024;
}

/// <summary>Stable error codes; the page translates them.</summary>
public static class TokenEmbeddingsErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string TooManyTokens = "TOO_MANY_TOKENS";
    public const string PositionOutOfRange = "POSITION_OUT_OF_RANGE";
    public const string PositionZeroNotAllowed = "POSITION_ZERO_NOT_ALLOWED";
    public const string TokenIdsDiffer = "TOKEN_IDS_DIFFER";
    public const string ModelFilesMissing = "MODEL_FILES_MISSING";
    public const string ModelFilesInvalid = "MODEL_FILES_INVALID";
    public const string OperationBusy = "OPERATION_BUSY";
    public const string ComputationTimeout = "COMPUTATION_TIMEOUT";
    public const string Failed = "TOKEN_EMBEDDINGS_FAILED";
}
