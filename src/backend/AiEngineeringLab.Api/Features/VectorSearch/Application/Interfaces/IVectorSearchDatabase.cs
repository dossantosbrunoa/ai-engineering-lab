namespace AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;

/// <summary>
/// The lab database as a whole: whether it can be reached and is prepared, preparing it, and its pgvector version.
/// </summary>
public interface IVectorSearchDatabase
{
    /// <summary>Checks that the database can be reached; a failure surfaces as an exception.</summary>
    Task EnsureReachableAsync(CancellationToken cancellationToken);

    /// <summary>Creates or updates the lab's tables.</summary>
    Task MigrateAsync(CancellationToken cancellationToken);

    /// <summary>True when the lab's tables are up to date, after a reachability check.</summary>
    Task<bool> IsPreparedAsync(CancellationToken cancellationToken);

    Task<string?> PgvectorVersionAsync(CancellationToken cancellationToken);
}
