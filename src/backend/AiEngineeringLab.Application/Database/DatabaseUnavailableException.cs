namespace AiEngineeringLab.Application.Database;

/// <summary>The lab database could not be reached (<see cref="DatabaseFailure.Unavailable"/>).</summary>
public sealed class DatabaseUnavailableException(Exception inner) : Exception("The lab database could not be reached.", inner);
