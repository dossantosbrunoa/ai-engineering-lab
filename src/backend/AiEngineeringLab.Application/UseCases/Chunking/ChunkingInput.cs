namespace AiEngineeringLab.Application.UseCases.Chunking;

/// <summary>What the learner sent, not checked yet. Chunk size and overlap only apply to the fixed strategy.</summary>
public sealed record ChunkingInput(string? Text, string? Strategy, int? ChunkSize, int? Overlap);
