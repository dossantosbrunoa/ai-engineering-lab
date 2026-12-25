using AiEngineeringLab.Application.Concurrency;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>
/// Lets one operation run at a time: preparing the database, loading or searching. Reading the status or the loading
/// progress, or cancelling the loading, is not an operation.
/// </summary>
public sealed class HybridSearchGate : OperationGate;
