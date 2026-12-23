using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Endpoints;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Entities;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database.Repositories;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application;

/// <summary>
/// Decides which of the HNSW and IVFFlat indexes are ready and builds the others. The indexes are not created by the
/// migrations: the background loading builds them when every passage of the corpus is loaded, because IVFFlat forms its
/// lists from the data that exists when it is built, and its number of lists depends on the size of the collection
/// (<see cref="VectorSearchLimits.IvfflatListsFor"/>). The SQL is in <see cref="VectorIndexBuildsRepository"/>.
/// </summary>
public sealed class VectorIndexes(VectorIndexBuildsRepository builds, VectorRecordsRepository records)
{
    /// <summary>
    /// Builds, one after the other, every index that is not ready (missing, built with other settings, or built for a
    /// collection of another size), telling <paramref name="onBuilding"/> which one starts. Called by the background
    /// loading when the collection is complete, with its own time limit for CREATE INDEX. An index that is ready is
    /// kept, so this is idempotent. Returns the methods built.
    /// </summary>
    public async Task<IReadOnlyList<string>> BuildPendingAsync(Action<string> onBuilding, TimeSpan commandTimeout, CancellationToken cancellationToken)
    {
        var notReady = (await StatusAsync(cancellationToken)).Where(index => !index.Ready).Select(index => index.Method).ToList();
        foreach (var method in notReady)
        {
            onBuilding(method);
            await builds.BuildAsync(method, await records.CountAsync(cancellationToken), commandTimeout, cancellationToken);
        }

        return notReady;
    }

    /// <summary>
    /// The state of both indexes, read from the database catalog (an index exists only if PostgreSQL has it), with
    /// the settings and build time recorded by the last successful build. An index is ready only when it was built
    /// with the lab's settings for the records stored now, so an index left by an earlier version, or built before the
    /// collection grew, is rebuilt instead of being searched.
    /// </summary>
    public async Task<IReadOnlyList<IndexStatus>> StatusAsync(CancellationToken cancellationToken)
    {
        var count = await records.CountAsync(cancellationToken);
        var sizes = await builds.ExistingIndexSizesAsync(cancellationToken);
        var recorded = await builds.BuildsAsync(cancellationToken);
        return [.. VectorSearchMethods.Indexed.Select(method =>
        {
            var exists = sizes.TryGetValue(VectorIndexBuildsRepository.IndexName(method), out var size);
            recorded.TryGetValue(method, out var build);
            return exists && build is not null && IsCurrent(build, count)
                ? new IndexStatus(method, true, build.Lists, build.M, build.EfConstruction, size, build.BuildMilliseconds, build.RecordCount)
                : new IndexStatus(method, false, null, null, null, null, null, null);
        })];
    }

    /// <summary>Built from the records stored now, with the settings the lab uses for that many records.</summary>
    public static bool IsCurrent(VectorIndexBuild build, int records) =>
        build.RecordCount == records &&
        (build.Method == VectorSearchMethods.IvfFlat
            ? build.Lists == VectorSearchLimits.IvfflatListsFor(records)
            : build.M == VectorSearchLimits.HnswM && build.EfConstruction == VectorSearchLimits.HnswEfConstruction);
}
