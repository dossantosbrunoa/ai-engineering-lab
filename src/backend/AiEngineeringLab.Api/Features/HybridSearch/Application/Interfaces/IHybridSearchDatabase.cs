namespace AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;

/// <summary>The lab's part of the database as a whole: whether it can be reached and is prepared, and preparing it.</summary>
public interface IHybridSearchDatabase
{
    /// <summary>Checks that the database can be reached; a failure surfaces as an exception.</summary>
    Task EnsureReachableAsync(CancellationToken cancellationToken);

    /// <summary>Creates or updates the lab's tables.</summary>
    Task MigrateAsync(CancellationToken cancellationToken);

    /// <summary>True when the lab's tables are up to date, after a reachability check.</summary>
    Task<bool> IsPreparedAsync(CancellationToken cancellationToken);
}
