namespace AiEngineeringLab.Application.UseCases.Chunking;

public static class ChunkingErrorCodes
{
    public const string TextRequired = "TEXT_REQUIRED";
    public const string TextTooLong = "TEXT_TOO_LONG";
    public const string StrategyRequired = "STRATEGY_REQUIRED";
    public const string StrategyUnsupported = "STRATEGY_UNSUPPORTED";
    public const string ChunkSizeRequired = "CHUNK_SIZE_REQUIRED";
    public const string ChunkSizeOutOfRange = "CHUNK_SIZE_OUT_OF_RANGE";
    public const string OverlapOutOfRange = "OVERLAP_OUT_OF_RANGE";
    public const string TooManyChunks = "TOO_MANY_CHUNKS";
}
