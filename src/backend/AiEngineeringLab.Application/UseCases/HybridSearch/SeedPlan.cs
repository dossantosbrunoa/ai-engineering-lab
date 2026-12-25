using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>What the background loading has to do: the corpus passages not stored yet, in corpus order.</summary>
public sealed record SeedPlan(Corpus Corpus, IReadOnlyList<CorpusPassage> Missing, int Stored);
