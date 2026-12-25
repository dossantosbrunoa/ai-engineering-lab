using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;

namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>
/// An embedding model that returns an invented vector for each text. A test chooses its digest and which call fails.
/// </summary>
public sealed class FakeHybridSearchOllamaClient : IHybridSearchOllamaClient
{
    public const string Digest = "current-digest";

    /// <summary>Where the calls are recorded, in order.</summary>
    public CallJournal Journal { get; init; } = new();

    /// <summary>The digest of each call, from 1; by default always <see cref="Digest"/>.</summary>
    public Func<int, ModelDigestResult> DigestOfCall { get; set; } = _ => new(Digest, null);

    /// <summary>The error of each embedding call, from 1; by default none fails.</summary>
    public Func<int, string?> ErrorOfEmbedCall { get; set; } = _ => null;

    public int DigestCalls { get; private set; }

    /// <summary>The texts of each embedding call, with its time limit when it has its own.</summary>
    public List<(IReadOnlyList<string> Texts, TimeSpan? Timeout)> EmbedCalls { get; } = [];

    public Task<EmbeddingBatchResult> EmbedDocumentsAsync(
        IReadOnlyList<string> texts, CancellationToken cancellationToken, TimeSpan? timeout = null) => Embed(texts, timeout);

    public Task<EmbeddingBatchResult> EmbedQueryAsync(string text, CancellationToken cancellationToken) => Embed([text], null);

    public async Task<ModelDigestResult> GetModelDigestAsync(CancellationToken cancellationToken)
    {
        await Journal.RecordAsync("digest");
        return DigestOfCall(++DigestCalls);
    }

    private async Task<EmbeddingBatchResult> Embed(IReadOnlyList<string> texts, TimeSpan? timeout)
    {
        await Journal.RecordAsync("embed");
        EmbedCalls.Add((texts, timeout));
        return ErrorOfEmbedCall(EmbedCalls.Count) is { } error
            ? EmbeddingBatchResult.Failure(error)
            : new EmbeddingBatchResult([.. texts.Select(_ => new[] { 1f, 0f })], null);
    }
}
