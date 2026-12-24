using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database;

namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>A database that is only its state: reachable or not, prepared or not.</summary>
public sealed class FakeHybridSearchDatabase : IHybridSearchDatabase
{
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
        await EnsureReachableAsync(cancellationToken);
        return Prepared;
    }
}
