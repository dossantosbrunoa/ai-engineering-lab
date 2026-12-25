using AiEngineeringLab.Application.Concurrency;

namespace AiEngineeringLab.Application.UseCases.TokenEmbeddings;

/// <summary>Lets one Run layers request run at a time, including the first model load (ADR-010).</summary>
public sealed class TokenEmbeddingsGate : OperationGate;
