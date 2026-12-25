using AiEngineeringLab.Api.Features.Chunking.Domain;
using AiEngineeringLab.Api.Features.Chunking.Endpoints;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.Chunking.Application;

/// <summary>
/// Validates a chunking request and returns every independent problem at once,
/// so the learner can fix all fields in one go.
/// </summary>
public static class ChunkingValidator
{
    public const int MaxTextLength = 100_000;
    public const int MinChunkSize = 10;
    public const int MaxChunkSize = 5_000;

    /// <summary>Also checked by <see cref="ChunkingRunner"/> after splitting by paragraph or sentence.</summary>
    public const int MaxChunks = 10_000;

    public static IReadOnlyList<LabError> Validate(ChunkingRequest request)
    {
        var errors = new List<LabError>();

        if (string.IsNullOrWhiteSpace(request.Text))
        {
            errors.Add(new(ChunkingErrorCodes.TextRequired, "text"));
        }
        else if (request.Text.Length > MaxTextLength)
        {
            errors.Add(new(ChunkingErrorCodes.TextTooLong, "text", Parameters(
                ("max", MaxTextLength), ("actual", request.Text.Length))));
        }

        if (string.IsNullOrWhiteSpace(request.Strategy))
        {
            errors.Add(new(ChunkingErrorCodes.StrategyRequired, "strategy"));
        }
        else if (!ChunkingStrategies.All.Contains(request.Strategy))
        {
            errors.Add(new(ChunkingErrorCodes.StrategyUnsupported, "strategy", Parameters(
                ("actual", request.Strategy), ("supported", ChunkingStrategies.All))));
        }

        // Chunk size and overlap only apply to the fixed strategy; other strategies ignore them.
        if (request.Strategy == ChunkingStrategies.Fixed)
        {
            ValidateFixedSettings(request, errors);
        }

        return errors;
    }

    private static void ValidateFixedSettings(ChunkingRequest request, List<LabError> errors)
    {
        if (request.ChunkSize is not { } chunkSize)
        {
            errors.Add(new(ChunkingErrorCodes.ChunkSizeRequired, "chunkSize"));
            return;
        }

        if (chunkSize < MinChunkSize || chunkSize > MaxChunkSize)
        {
            errors.Add(new(ChunkingErrorCodes.ChunkSizeOutOfRange, "chunkSize", Parameters(
                ("min", MinChunkSize), ("max", MaxChunkSize), ("actual", chunkSize))));
            return; // The valid overlap range depends on a valid chunk size.
        }

        var overlap = request.Overlap ?? 0;
        if (overlap < 0 || overlap >= chunkSize)
        {
            errors.Add(new(ChunkingErrorCodes.OverlapOutOfRange, "overlap", Parameters(
                ("min", 0), ("max", chunkSize - 1), ("actual", overlap))));
            return;
        }

        // Reject huge runs before doing the work. Only checked when the text itself is valid.
        if (errors.Count == 0 && request.Text is { } text)
        {
            var estimated = EstimateFixedChunkCount(text.Length, chunkSize, overlap);
            if (estimated > MaxChunks)
            {
                errors.Add(TooManyChunks(estimated));
            }
        }
    }

    /// <summary>ceil((textLength - overlap) / (chunkSize - overlap)), and 1 for short texts.</summary>
    public static int EstimateFixedChunkCount(int textLength, int chunkSize, int overlap)
    {
        if (textLength <= chunkSize) return 1;
        var step = chunkSize - overlap;
        return (int)Math.Ceiling((textLength - overlap) / (double)step);
    }

    public static LabError TooManyChunks(int estimated) =>
        new(ChunkingErrorCodes.TooManyChunks, null, Parameters(("max", MaxChunks), ("estimated", estimated)));

    private static Dictionary<string, object> Parameters(params (string Key, object Value)[] values) =>
        values.ToDictionary(pair => pair.Key, pair => pair.Value);
}
