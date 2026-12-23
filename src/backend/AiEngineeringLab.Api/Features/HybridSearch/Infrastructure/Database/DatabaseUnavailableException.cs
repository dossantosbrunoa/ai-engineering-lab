namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Database;

/// <summary>The lab database could not be reached (DATABASE_UNAVAILABLE).</summary>
public sealed class DatabaseUnavailableException(Exception inner) : Exception("The lab database could not be reached.", inner);
