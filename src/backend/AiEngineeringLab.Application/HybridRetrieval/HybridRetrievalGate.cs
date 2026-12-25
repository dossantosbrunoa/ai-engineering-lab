using AiEngineeringLab.Application.Concurrency;

namespace AiEngineeringLab.Application.HybridRetrieval;

/// <summary>
/// Lets one operation on the collection run at a time, in every lab that uses it: preparing the database, loading or
/// searching. Reading the status or the loading progress, or cancelling the loading, is not an operation.
/// </summary>
public sealed class HybridRetrievalGate : OperationGate;
