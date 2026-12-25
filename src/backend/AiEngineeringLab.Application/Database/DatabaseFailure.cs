namespace AiEngineeringLab.Application.Database;

/// <summary>Why a database operation failed. Each lab turns it into its own public error code.</summary>
public enum DatabaseFailure
{
    /// <summary>The database could not be reached.</summary>
    Unavailable,

    /// <summary>A table or the vector type does not exist yet.</summary>
    NotPrepared,

    /// <summary>The database did not answer in time.</summary>
    Timeout,

    /// <summary>Any other error that the database reported.</summary>
    Other,
}
