using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Application.UseCases.VectorSearch;

/// <summary>
/// The state of the background loading (<see cref="SeedJob"/>), kept in memory only. <c>Phase</c> is
/// <see cref="SeedPhases.Embedding"/> while passages are embedded and stored, <see cref="SeedPhases.Indexing"/> while the
/// indexes are built, and null when nothing runs. <c>TargetSize</c> is the number of passages being loaded: every passage
/// of the corpus. <c>Committed</c> counts those stored so far. When the loading stops, <c>Running</c> becomes false and
/// <c>Error</c> keeps the error that stopped it, if any, until the next start. A restarted API starts with nothing running;
/// the stored passages stay, and starting again continues from them.
/// </summary>
public sealed record SeedProgress(
    bool Running,
    int? TargetSize,
    int Committed,
    string? Phase,
    string? IndexBuilding,
    bool CancelRequested,
    LabError? Error)
{
    public static readonly SeedProgress Idle = new(false, null, 0, null, null, false, null);
}
