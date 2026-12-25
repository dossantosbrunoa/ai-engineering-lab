namespace AiEngineeringLab.Application.Database;

/// <summary>Finds out what a database exception means, so no other layer needs to know the database driver.</summary>
public interface IDatabaseFailureClassifier
{
    /// <summary>The reason of this exception or of one that it wraps, or null when it is not a database problem.</summary>
    DatabaseFailure? Classify(Exception exception);
}
