using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Database;

namespace AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

/// <summary>A database that is only its state: reachable or not, prepared or not.</summary>
public sealed class FakeVectorSearchDatabase : IVectorSearchDatabase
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

    public Task<string?> PgvectorVersionAsync(CancellationToken cancellationToken) => Task.FromResult<string?>("0.8.7");
}
