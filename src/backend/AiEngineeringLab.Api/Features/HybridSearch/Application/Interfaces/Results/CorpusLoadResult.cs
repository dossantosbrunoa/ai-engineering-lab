using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;

/// <summary>The corpus, or why it cannot be used: CORPUS_MISSING or CORPUS_INVALID with a stable reason.</summary>
public sealed record CorpusLoadResult(Corpus? Corpus, string? ErrorCode, string? Reason)
{
    public static CorpusLoadResult Missing() => new(null, HybridSearchErrorCodes.CorpusMissing, null);

    public static CorpusLoadResult Invalid(string reason) => new(null, HybridSearchErrorCodes.CorpusInvalid, reason);
}
