using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>
/// The state of the background loading (<see cref="SeedJob"/>), kept in memory only. <c>Committed</c> counts the
/// stored passages of the corpus. When the loading stops, <c>Running</c> becomes false and <c>Error</c> keeps the error
/// that stopped it, if any, until the next start.
/// </summary>
public sealed record SeedProgress(bool Running, int? Expected, int Committed, bool CancelRequested, LabError? Error)
{
    public static readonly SeedProgress Idle = new(false, null, 0, false, null);
}
