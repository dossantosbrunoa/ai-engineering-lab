namespace AiEngineeringLab.Api.Features.Chunking.Domain;

public static class ChunkingLimits
{
    public const int MaxTextLength = 100_000;
    public const int MinChunkSize = 10;
    public const int MaxChunkSize = 5_000;
    public const int MaxChunks = 10_000;
    public const long MaxRequestBodyBytes = 1_048_576; // 1 MB
}
