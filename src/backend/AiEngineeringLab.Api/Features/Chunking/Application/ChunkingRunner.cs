using AiEngineeringLab.Api.Features.Chunking.Domain;
using AiEngineeringLab.Api.Features.Chunking.Endpoints;
using AiEngineeringLab.Api.Http;

namespace AiEngineeringLab.Api.Features.Chunking.Application;

public sealed record ChunkingOutcome(ChunkingResponse? Response, IReadOnlyList<LabError> Errors)
{
    public bool IsValid => Response is not null;
}

/// <summary>Validates a request, runs the selected strategy and builds the response.</summary>
public static class ChunkingRunner
{
    public const string CountingUnit = "utf16-code-unit";

    public static ChunkingOutcome Run(ChunkingRequest request)
    {
        var errors = ChunkingValidator.Validate(request);
        if (errors.Count > 0) return new ChunkingOutcome(null, errors);

        var text = request.Text!;
        var strategy = request.Strategy!;

        var (spans, configuration) = strategy switch
        {
            ChunkingStrategies.Fixed => RunFixed(text, request.ChunkSize!.Value, request.Overlap ?? 0),
            ChunkingStrategies.Paragraph => (ParagraphChunker.Split(text), new ChunkingConfiguration(null, null)),
            ChunkingStrategies.Sentence => (SentenceChunker.Split(text), new ChunkingConfiguration(null, null)),
            _ => throw new InvalidOperationException($"Strategy '{strategy}' passed validation but is not implemented."),
        };

        // Paragraph and sentence counts cannot be estimated up front, so check after splitting.
        if (spans.Count > ChunkingLimits.MaxChunks)
        {
            return new ChunkingOutcome(null, [ChunkingValidator.TooManyChunks(spans.Count)]);
        }

        var chunks = ChunkMetrics.BuildChunks(text, spans);
        var metrics = ChunkMetrics.Calculate(text.Length, chunks);

        return new ChunkingOutcome(new ChunkingResponse(strategy, configuration, CountingUnit, chunks, metrics), []);
    }

    private static (IReadOnlyList<SourceSpan>, ChunkingConfiguration) RunFixed(string text, int chunkSize, int overlap) =>
        (FixedSizeChunker.Split(text, chunkSize, overlap), new ChunkingConfiguration(chunkSize, overlap));
}
