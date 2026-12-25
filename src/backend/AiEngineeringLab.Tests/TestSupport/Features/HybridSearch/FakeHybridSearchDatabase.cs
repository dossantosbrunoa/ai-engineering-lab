using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database;

namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>A database that is only its state: reachable or not, prepared or not.</summary>
public sealed class FakeHybridSearchDatabase : IHybridSearchDatabase
{
    /// <summary>Where the calls are recorded, in order.</summary>
    public CallJournal Journal { get; init; } = new();

    public bool Reachable { get; set; } = true;

    public bool Prepared { get; set; } = true;

    public Task EnsureReachableAsync(CancellationToken cancellationToken) =>
        Reachable ? Task.CompletedTask : Task.FromException(new DatabaseUnavailableException(new TimeoutException()));

    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await EnsureReachableAsync(cancellationToken);
        Prepared = true;
    }

    public async Task<bool> IsPreparedAsync(CancellationToken cancellationToken)
    {
        await Journal.RecordAsync("prepared");
        await EnsureReachableAsync(cancellationToken);
        return Prepared;
    }
}
