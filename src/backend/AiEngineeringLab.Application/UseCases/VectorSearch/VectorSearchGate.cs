using AiEngineeringLab.Application.Concurrency;

namespace AiEngineeringLab.Application.UseCases.VectorSearch;

/// <summary>
/// Lets one operation run at a time: preparing the database, loading (with its index builds) or searching. Reading the
/// status or the loading progress, or cancelling the loading, is not an operation.
/// </summary>
public sealed class VectorSearchGate : OperationGate;
