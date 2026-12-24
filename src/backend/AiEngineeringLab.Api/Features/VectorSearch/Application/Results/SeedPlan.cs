using AiEngineeringLab.Api.Features.VectorSearch.Domain;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application.Results;

/// <summary>
/// What the background loading has to do: the passages of the target that are not stored yet, in corpus order, and
/// how many are stored already.
/// </summary>
public sealed record SeedPlan(int TargetSize, Corpus Corpus, IReadOnlyList<CorpusPassage> Missing, int Stored);
