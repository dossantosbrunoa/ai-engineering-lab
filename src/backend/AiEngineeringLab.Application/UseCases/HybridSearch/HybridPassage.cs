using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>One passage of the combined list, with its score and its position in each of the other two.</summary>
public sealed record HybridPassage(CorpusPassage Passage, FusedPassage Fusion);
