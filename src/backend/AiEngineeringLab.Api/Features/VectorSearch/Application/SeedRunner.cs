using AiEngineeringLab.Api.Features.VectorSearch.Application.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Files;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Ollama;
using AiEngineeringLab.Api.Http;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application;

/// <summary>
/// The loading of the sample passages: the checks before it and its steps, in batches. <see cref="SeedJob"/> decides
/// when it runs, follows its progress and cancels it. The SQL is in <see cref="VectorRecordsRepository"/>.
/// </summary>
public sealed class SeedRunner(
    VectorSearchDatabase database,
    VectorRecordsRepository records,
    CorpusReader corpusReader,
    VectorSearchOllamaClient ollama,
    IndexRunner indexes,
    IOptions<VectorSearchOptions> options)
{
    /// <summary>
    /// The checks made before the background loading starts, inside the learner's request, so a problem is reported at
    /// once: the database is prepared, the corpus is valid, the stored passages come from the same corpus and the same
    /// model. The target is every passage of the corpus. Returns those not stored yet, in corpus order.
    /// </summary>
    public async Task<Outcome<SeedPlan>> PrepareAsync(CancellationToken cancellationToken)
    {
        if (!await database.IsPreparedAsync(cancellationToken)) return Outcome<SeedPlan>.Failure(VectorSearchErrorCodes.DatabaseNotPrepared);

        var corpusResult = await corpusReader.LoadAsync(cancellationToken);
        if (corpusResult.Corpus is not { } corpus) return new(null, VectorSearchErrors.Corpus(corpusResult));

        var storedCorpora = await records.SeedCorporaAsync(cancellationToken);
        if (storedCorpora.Any(sha => sha != corpus.Sha256)) return Outcome<SeedPlan>.Failure(VectorSearchErrorCodes.CorpusMismatch);

        var (_, digestError) = await CheckDigestAsync(cancellationToken);
        if (digestError is not null) return new(null, digestError);

        var target = corpus.Records;
        var stored = await records.StoredSourceIdsAsync([.. target.Select(record => record.Id)], cancellationToken);
        var missing = target.Where(record => !stored.Contains(record.Id)).ToList();
        return Outcome<SeedPlan>.Success(new SeedPlan(target.Count, corpus, missing, target.Count - missing.Count));
    }

    /// <summary>
    /// Embeds the missing passages in batches of <see cref="VectorSearchOptions.SeedBatchSize"/> and stores each batch in
    /// one transaction (<see cref="VectorRecordsRepository.InsertBatchAsync"/>), then builds every index that is not
    /// ready. No transaction is held while Ollama works. Inserting the same passage twice is impossible (unique source
    /// ID, ON CONFLICT DO NOTHING), so a repeated or interrupted loading never duplicates rows, and a cancelled loading
    /// keeps every committed batch. In the transaction that stores the first new passages, it drops the indexes, which
    /// would be rebuilt for the new size anyway; if the first batch cannot be embedded or stored, the collection and its
    /// indexes stay as they were. Returns the error that stopped it, or null.
    /// </summary>
    public async Task<LabError?> RunAsync(
        SeedPlan plan, Action<int> onCommitted, Action<string> onBuildingIndex, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var indexesDropped = false;
        var committed = plan.Stored;
        foreach (var batch in plan.Missing.Chunk(settings.SeedBatchSize))
        {
            var (digest, digestError) = await CheckDigestAsync(cancellationToken);
            if (digestError is not null) return digestError;

            var result = await ollama.EmbedDocumentsAsync([.. batch.Select(record => record.Text)], cancellationToken, settings.SeedTimeout);
            if (result.ErrorCode is { } embedError) return VectorSearchErrors.Ollama(embedError, settings.Model);

            // The indexes are dropped in the transaction of the first batch, so only if that batch is stored.
            await records.InsertBatchAsync(batch, plan.Corpus, result.Embeddings!, digest!, dropIndexesFirst: !indexesDropped, cancellationToken);

            indexesDropped = true;
            committed += batch.Length;
            onCommitted(committed);
        }

        await indexes.BuildPendingAsync(onBuildingIndex, settings.IndexBuildTimeout, cancellationToken);
        return null;
    }

    /// <summary>Reads the model digest from Ollama and checks it against the stored vectors.</summary>
    private async Task<(string? Digest, LabError? Error)> CheckDigestAsync(CancellationToken cancellationToken)
    {
        var current = await ollama.GetModelDigestAsync(cancellationToken);
        if (current.ErrorCode is { } error) return (null, VectorSearchErrors.Ollama(error, options.Value.Model));

        var stored = await records.StoredDigestAsync(cancellationToken);
        return ModelDigest.Matches(stored, current.Digest)
            ? (current.Digest, null)
            : (null, VectorSearchErrors.ModelChanged(stored!, current.Digest!));
    }
}
