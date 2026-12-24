namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>
/// The stored collection as a whole: the corpus and the model recorded when its loading started (null when no loading
/// was recorded), how many passages are stored, and the corpus and model digest each stored passage came from.
/// </summary>
public sealed record StoredCollection(
    string? CorpusSha256,
    int? ExpectedCount,
    string? ModelTag,
    string? ModelDigest,
    string? EmbeddingProfile,
    int StoredCount,
    IReadOnlyCollection<(string CorpusSha256, string ModelDigest)> PassageOrigins)
{
    /// <summary>True when a loading was recorded. The record is written before the first batch.</summary>
    public bool Started => CorpusSha256 is not null;

    /// <summary>True when every stored passage comes from the recorded corpus and model digest.</summary>
    public bool Consistent =>
        Started && PassageOrigins.All(origin => origin.CorpusSha256 == CorpusSha256 && origin.ModelDigest == ModelDigest);

    /// <summary>True when a search can use it: every expected passage is stored, from one corpus and one model.</summary>
    public bool Complete => Consistent && StoredCount == ExpectedCount;

    /// <summary>
    /// True when loading more passages would not make it usable: it has passages of another corpus or model, or
    /// passages without the record of their loading.
    /// </summary>
    public bool MustBeReset => Started ? !Consistent : StoredCount > 0;

    /// <summary>
    /// True when the collection cannot belong to this corpus: its record or a stored passage has another corpus
    /// SHA-256, or passages are stored without the record. Such passages come from a loading this lab did not record,
    /// so their corpus cannot be trusted either. Used by the status, so the page can say it at once, and by the start
    /// of a loading, which refuses it (CORPUS_MISMATCH).
    /// </summary>
    public bool ComesFromAnotherCorpus(string corpusSha256) =>
        (Started && CorpusSha256 != corpusSha256) ||
        PassageOrigins.Any(origin => origin.CorpusSha256 != corpusSha256) ||
        (!Started && PassageOrigins.Count > 0);

    /// <summary>
    /// True when new embeddings can be compared with the stored ones: they come from the same version of the model, or
    /// no loading was recorded yet. Vectors of different models are not in the same vector space.
    /// </summary>
    public bool AcceptsModel(string? digest) => ModelDigest is null || ModelDigest == digest;
}
