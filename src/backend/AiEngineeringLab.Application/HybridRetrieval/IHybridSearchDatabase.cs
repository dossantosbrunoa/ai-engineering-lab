namespace AiEngineeringLab.Application.HybridRetrieval;

/// <summary>The schema of the collection as a whole: whether it can be reached and is prepared, and preparing it.</summary>
public interface IHybridSearchDatabase
{
    /// <summary>Checks that the database can be reached; a failure surfaces as an exception.</summary>
    Task EnsureReachableAsync(CancellationToken cancellationToken);

    /// <summary>Creates or updates the tables of the collection.</summary>
    Task MigrateAsync(CancellationToken cancellationToken);

    /// <summary>True when the tables of the collection are up to date, after a reachability check.</summary>
    Task<bool> IsPreparedAsync(CancellationToken cancellationToken);
}
