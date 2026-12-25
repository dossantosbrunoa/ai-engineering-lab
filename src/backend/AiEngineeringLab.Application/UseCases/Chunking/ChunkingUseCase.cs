using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Domain.Chunking;

namespace AiEngineeringLab.Application.UseCases.Chunking;

/// <summary>Validates the input, runs the selected strategy and measures the chunks.</summary>
public sealed class ChunkingUseCase
{
    public Outcome<ChunkingResult> Run(ChunkingInput input)
    {
        var errors = ChunkingValidator.Validate(input);
        if (errors.Count > 0) return Outcome<ChunkingResult>.Failure(errors);

        var text = input.Text!;
        var strategy = input.Strategy!;

        int? chunkSize = null, overlap = null;
        if (strategy == ChunkingStrategies.Fixed) (chunkSize, overlap) = (input.ChunkSize!.Value, input.Overlap ?? 0);

        var spans = strategy switch
        {
            ChunkingStrategies.Fixed => FixedSizeChunker.Split(text, chunkSize!.Value, overlap!.Value),
            ChunkingStrategies.Paragraph => ParagraphChunker.Split(text),
            ChunkingStrategies.Sentence => SentenceChunker.Split(text),
            _ => throw new InvalidOperationException($"Strategy '{strategy}' passed validation but is not implemented."),
        };

        // Paragraph and sentence counts cannot be estimated up front, so check after splitting.
        if (spans.Count > ChunkingValidator.MaxChunks)
        {
            return Outcome<ChunkingResult>.Failure(ChunkingValidator.TooManyChunks(spans.Count));
        }

        var chunks = Chunk.FromSpans(text, spans);
        var metrics = ChunkingMetrics.For(text.Length, chunks);

        return Outcome<ChunkingResult>.Success(new ChunkingResult(strategy, chunkSize, overlap, chunks, metrics));
    }
}
