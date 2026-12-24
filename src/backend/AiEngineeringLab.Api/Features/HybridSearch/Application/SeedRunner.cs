using AiEngineeringLab.Api.Features.HybridSearch.Application.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Entities;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Ollama;
using AiEngineeringLab.Api.Http;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.HybridSearch.Application;

/// <summary>
/// The loading of the sample passages: the checks before it and its steps, in batches. <see cref="SeedJob"/> decides
/// when it runs, follows its progress and cancels it. The SQL is in <see cref="PassagesRepository"/> and
/// <see cref="CollectionRepository"/>.
/// </summary>
public sealed class SeedRunner(
    HybridSearchDatabase database,
    CollectionRunner collection,
    CollectionRepository collectionRows,
    PassagesRepository passages,
    CorpusReader corpusReader,
    HybridSearchOllamaClient ollama,
    IOptions<HybridSearchOptions> options)
{
    /// <summary>
    /// The checks made before the background loading starts, inside the learner's request, so a problem is reported at
    /// once: the database is prepared, the corpus is valid, the stored passages come from the same corpus and the same
    /// model. Then it writes the collection row and returns the passages that are not stored yet, in corpus order.
    /// </summary>
    public async Task<Outcome<SeedPlan>> PrepareAsync(CancellationToken cancellationToken)
    {
        if (!await database.IsPreparedAsync(cancellationToken)) return Outcome<SeedPlan>.Failure(HybridSearchErrorCodes.DatabaseNotPrepared);

        var corpusResult = await corpusReader.LoadAsync(cancellationToken);
        if (corpusResult.Corpus is not { } corpus) return new(null, HybridSearchErrors.Corpus(corpusResult));

        var stored = await collection.GetStoredAsync(cancellationToken);
        if (stored.ComesFromAnotherCorpus(corpus.Sha256)) return Outcome<SeedPlan>.Failure(HybridSearchErrorCodes.CorpusMismatch);

        var (digest, digestError) = await CheckDigestAsync(stored, cancellationToken);
        if (digestError is not null) return new(null, digestError);

        if (!stored.Started)
        {
            await collectionRows.AddAsync(new CollectionInfo
            {
                Id = 1, CorpusSha256 = corpus.Sha256, ExpectedCount = corpus.Passages.Count, ModelTag = options.Value.Model,
                ModelDigest = digest!, EmbeddingProfile = EmbeddingFormats.DocumentProfile,
            }, cancellationToken);
        }

        var missing = corpus.MissingFrom(await passages.SourceIdsAsync(cancellationToken));
        return Outcome<SeedPlan>.Success(new SeedPlan(corpus, missing, corpus.Passages.Count - missing.Count));
    }

    /// <summary>
    /// Embeds the missing passages in batches of <see cref="HybridSearchOptions.SeedBatchSize"/> with the document
    /// profile and stores each batch in one transaction (<see cref="PassagesRepository.InsertBatchAsync"/>). No
    /// transaction is held while Ollama works. Inserting the same passage twice is impossible (unique source ID, ON
    /// CONFLICT DO NOTHING), so a repeated or interrupted loading never duplicates rows, and a cancelled loading keeps
    /// every committed batch. Returns the error that stopped it, or null.
    /// </summary>
    public async Task<LabError?> RunAsync(SeedPlan plan, Action<int> onCommitted, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var stored = await collection.GetStoredAsync(cancellationToken);
        if (!stored.Started) throw new InvalidOperationException("The collection row of this loading is missing.");
        var committed = plan.Stored;
        foreach (var batch in plan.Missing.Chunk(settings.SeedBatchSize))
        {
            var (_, digestError) = await CheckDigestAsync(stored, cancellationToken);
            if (digestError is not null) return digestError;

            var result = await ollama.EmbedDocumentsAsync([.. batch.Select(passage => passage.Content)], cancellationToken, settings.SeedTimeout);
            if (result.ErrorCode is { } embedError) return HybridSearchErrors.Ollama(embedError, settings.Model);

            await passages.InsertBatchAsync(batch, plan.Corpus.Sha256, result.Embeddings!, stored.ModelDigest!, cancellationToken);

            committed += batch.Length;
            onCommitted(committed);
        }

        return null;
    }

    /// <summary>Reads the model digest from Ollama and checks it against the stored vectors' digest, if any.</summary>
    private async Task<(string? Digest, LabError? Error)> CheckDigestAsync(StoredCollection stored, CancellationToken cancellationToken)
    {
        var current = await ollama.GetModelDigestAsync(cancellationToken);
        if (current.ErrorCode is { } error) return (null, HybridSearchErrors.Ollama(error, options.Value.Model));

        return stored.AcceptsModel(current.Digest)
            ? (current.Digest, null)
            : (null, HybridSearchErrors.ModelChanged(stored.ModelDigest!, current.Digest!));
    }
}
