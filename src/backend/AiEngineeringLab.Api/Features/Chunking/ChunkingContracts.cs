namespace AiEngineeringLab.Api.Features.Chunking;

// HTTP JSON contracts for POST /api/labs/chunking/run. Property names are serialized in camelCase.
// All lengths and offsets are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record ChunkingRequest(string? Text, string? Strategy, int? ChunkSize, int? Overlap);

/// <summary>Only the parameters that were applied; null when the strategy does not use them.</summary>
public sealed record ChunkingConfiguration(int? ChunkSize, int? Overlap);

/// <summary>One piece of the source text: <c>Content == text[Start..End)</c>.</summary>
public sealed record Chunk(
    int Index,
    int Start,
    int End,
    int Length,
    int OverlapWithPrevious,
    bool EndsMidWord,
    string Content);

public sealed record ChunkingMetrics(
    int TextLength,
    int ChunkCount,
    int TotalChunkLength,
    int CoveredLength,
    int UncoveredLength,
    int RepeatedLength,
    double RedundancyRatio,
    int MinChunkLength,
    int MaxChunkLength,
    double AverageChunkLength,
    int MidWordCuts);

public sealed record ChunkingResponse(
    string Strategy,
    ChunkingConfiguration Configuration,
    string CountingUnit,
    IReadOnlyList<Chunk> Chunks,
    ChunkingMetrics Metrics);

/// <summary>A stable, machine-readable error. The frontend localizes it from Code and Parameters.</summary>
public sealed record ChunkingError(string Code, string? Field = null, IReadOnlyDictionary<string, object>? Parameters = null);

/// <summary>RFC 7807 problem details with a list of stable error codes.</summary>
public sealed record ChunkingProblem(string Type, string Title, int Status, IReadOnlyList<ChunkingError> Errors);

/// <summary>A half-open range [Start, End) of positions in the source text.</summary>
public readonly record struct SourceSpan(int Start, int End)
{
    public int Length => End - Start;
}

public static class ChunkingStrategies
{
    public const string Fixed = "fixed";
    public const string Paragraph = "paragraph";
    public const string Sentence = "sentence";

    public static readonly IReadOnlyList<string> All = [Fixed, Paragraph, Sentence];
}

public static class ChunkingLimits
{
    public const int MaxTextLength = 100_000;
    public const int MinChunkSize = 10;
    public const int MaxChunkSize = 5_000;
    public const int MaxChunks = 10_000;
    public const long MaxRequestBodyBytes = 1_048_576; // 1 MB
}

public static class ChunkingErrorCodes
{
    public const string InvalidRequest = "INVALID_REQUEST";
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string StrategyRequired = "STRATEGY_REQUIRED";
    public const string StrategyUnsupported = "STRATEGY_UNSUPPORTED";
    public const string ChunkSizeRequired = "CHUNK_SIZE_REQUIRED";
    public const string ChunkSizeOutOfRange = "CHUNK_SIZE_OUT_OF_RANGE";
    public const string OverlapOutOfRange = "OVERLAP_OUT_OF_RANGE";
    public const string TooManyChunks = "TOO_MANY_CHUNKS";
}
