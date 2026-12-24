using AiEngineeringLab.Api.Features.VectorSearch.Application.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Endpoints;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Repositories;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Ollama;
using AiEngineeringLab.Api.Http;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application;

/// <summary>
/// Finds the K stored passages closest to the learner's text with exact search, HNSW or IVFFlat, checks the executed
/// plan, takes the median time and compares each approximate result with the exact one (recall). The query, its
/// planner settings and its timing are in <see cref="VectorRecordsRepository"/>.
/// </summary>
public sealed class VectorSearchRunner(
    VectorSearchDatabase database,
    VectorRecordsRepository records,
    IndexRunner indexes,
    VectorSearchOllamaClient ollama,
    IOptions<VectorSearchOptions> options)
{
    public async Task<Outcome<SearchResponse>> SearchAsync(SearchRequest request, CancellationToken cancellationToken)
    {
        if (!await database.IsPreparedAsync(cancellationToken)) return Outcome<SearchResponse>.Failure(VectorSearchErrorCodes.DatabaseNotPrepared);

        var k = request.K!.Value;
        var methods = request.Methods!;
        var efSearch = VectorSearchValidator.EffectiveEfSearch(request);
        var probes = request.Probes ?? VectorSearchValidator.DefaultProbes;

        var stored = await records.GetCollectionAsync(cancellationToken);
        var count = stored.Count;
        if (count < k)
        {
            return Outcome<SearchResponse>.Failure(VectorSearchErrorCodes.NotEnoughRecords, "k", new() { ["required"] = k, ["available"] = count });
        }

        var indexStatus = await indexes.GetStatusAsync(cancellationToken);
        foreach (var method in methods.Where(VectorSearchMethods.Indexed.Contains))
        {
            if (!indexStatus.Single(index => index.Method == method).Ready)
            {
                return Outcome<SearchResponse>.Failure(VectorSearchErrorCodes.IndexNotReady, "methods", new() { ["method"] = method });
            }
        }

        var lists = indexStatus.Single(index => index.Method == VectorSearchMethods.IvfFlat).Lists ?? VectorSearchValidator.MaxIvfflatLists;
        if (methods.Contains(VectorSearchMethods.IvfFlat) && probes > lists)
        {
            return Outcome<SearchResponse>.Failure(VectorSearchErrorCodes.ProbesOutOfRange, "probes", new() { ["min"] = 1, ["max"] = lists });
        }

        // Embedding happens after the checks above, so a request that cannot run never waits for Ollama, and before
        // the searches, so its time is never part of a measured search time.
        var (embedding, embedError) = await EmbedQueryAsync(request.Text!, stored, cancellationToken);
        if (embedError is not null) return new(null, embedError);

        // First the baseline for recall: exact search, K + 1 rows so a tie at the boundary can be detected, untimed.
        var exact = await records.SearchAsync(
            VectorSearchMethods.Exact, embedding!, k + 1, timedRuns: 0, efSearch, probes, cancellationToken);
        var boundaryTie = exact.HasBoundaryTie(k);

        // Then each chosen method, timed, one after the other.
        var results = new List<MethodResult>();
        foreach (var method in methods)
        {
            var run = await records.SearchAsync(method, embedding!, k, SearchRun.TimedRuns, efSearch, probes, cancellationToken);
            results.Add(new MethodResult(
                method,
                run.MethodUsed,
                run.PlanMatches,
                Items(run.Neighbors),
                run.Median(),
                run.TimedRunsMilliseconds,
                run.IsApproximate && run.PlanMatches ? run.Recall(exact, k, count) : null,
                run.IsApproximate ? run.Missed(exact, k) : [],
                run.IsApproximate && boundaryTie,
                Settings(method, efSearch, probes, lists)));
        }

        return Outcome<SearchResponse>.Success(new SearchResponse(k, count, EmbeddingFormats.QueryProfile, Items(exact.Neighbors.Take(k)), results));
    }

    private static IReadOnlyList<SearchResultItem> Items(IEnumerable<Neighbor> neighbors) =>
        [.. neighbors.Select((item, index) => new SearchResultItem(index + 1, item.Id, item.Kind, item.TextStart, item.Source, item.Distance))];

    /// <summary>
    /// Embeds the learner's search text, unchanged, with the query profile; it is never stored. The model digest must
    /// match the stored vectors, so the text and the passages are compared in the same vector space.
    /// </summary>
    private async Task<(float[]? Embedding, LabError? Error)> EmbedQueryAsync(
        string text, StoredCollection stored, CancellationToken cancellationToken)
    {
        var model = options.Value.Model;
        var current = await ollama.GetModelDigestAsync(cancellationToken);
        if (current.ErrorCode is { } digestError) return (null, VectorSearchErrors.Ollama(digestError, model));

        if (!stored.AcceptsModel(current.Digest)) return (null, VectorSearchErrors.ModelChanged(stored.ModelDigest!, current.Digest!));

        var result = await ollama.EmbedQueryAsync(text, cancellationToken);
        return result.ErrorCode is { } embedError ? (null, VectorSearchErrors.Ollama(embedError, model)) : (result.Embeddings![0], null);
    }

    private static IReadOnlyDictionary<string, int> Settings(string method, int efSearch, int probes, int lists) => method switch
    {
        VectorSearchMethods.Hnsw => new Dictionary<string, int>
        {
            ["efSearch"] = efSearch,
            ["m"] = VectorIndex.HnswM,
            ["efConstruction"] = VectorIndex.HnswEfConstruction,
        },
        VectorSearchMethods.IvfFlat => new Dictionary<string, int> { ["probes"] = probes, ["lists"] = lists },
        _ => new Dictionary<string, int>(),
    };
}
