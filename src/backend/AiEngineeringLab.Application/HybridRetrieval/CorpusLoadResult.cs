using AiEngineeringLab.Domain.HybridSearch;

namespace AiEngineeringLab.Application.HybridRetrieval;

/// <summary>The corpus, or why it cannot be used: CORPUS_MISSING or CORPUS_INVALID with a stable reason.</summary>
public sealed record CorpusLoadResult(Corpus? Corpus, string? ErrorCode, string? Reason)
{
    public static CorpusLoadResult Missing() => new(null, HybridRetrievalErrorCodes.CorpusMissing, null);

    public static CorpusLoadResult Invalid(string reason) => new(null, HybridRetrievalErrorCodes.CorpusInvalid, reason);
}
