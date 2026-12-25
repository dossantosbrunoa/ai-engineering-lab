using AiEngineeringLab.Domain.VectorSearch;

namespace AiEngineeringLab.Application.UseCases.VectorSearch;

/// <summary>The corpus, or why it cannot be used: CORPUS_MISSING or CORPUS_INVALID with a stable reason.</summary>
public sealed record CorpusLoadResult(Corpus? Corpus, string? ErrorCode, string? Reason)
{
    public static CorpusLoadResult Missing() => new(null, VectorSearchErrorCodes.CorpusMissing, null);

    public static CorpusLoadResult Invalid(string reason) => new(null, VectorSearchErrorCodes.CorpusInvalid, reason);
}
