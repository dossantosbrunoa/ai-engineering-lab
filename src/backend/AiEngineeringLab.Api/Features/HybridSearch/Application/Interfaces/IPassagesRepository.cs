using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;

/// <summary>The stored passages: their counts and checks, the loading of a batch and the reads of both searches.</summary>
public interface IPassagesRepository
{
    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>Every pair of corpus SHA-256 and model digest the stored passages came from: only one when they are consistent.</summary>
    Task<IReadOnlyCollection<(string CorpusSha256, string ModelDigest)>> OriginsAsync(CancellationToken cancellationToken);

    /// <summary>The source IDs of every stored passage.</summary>
    Task<HashSet<string>> SourceIdsAsync(CancellationToken cancellationToken);

    /// <summary>Stores one batch of passages and their embeddings in one transaction; a passage already stored is skipped.</summary>
    Task InsertBatchAsync(
        IReadOnlyList<CorpusPassage> batch, string corpusSha256, IReadOnlyList<float[]> embeddings, string digest, CancellationToken cancellationToken);

    /// <summary>Every stored passage, in source ID order, for the lexical search.</summary>
    Task<List<CorpusPassage>> ReadAllAsync(CancellationToken cancellationToken);

    /// <summary>The <paramref name="limit"/> passages nearest to the query vector, with their cosine distance.</summary>
    Task<List<NearestPassageResult>> NearestAsync(float[] query, int limit, CancellationToken cancellationToken);
}
