using AiEngineeringLab.Domain.TokenEmbeddings;

namespace AiEngineeringLab.Application.UseCases.TokenEmbeddings;

/// <summary>The selected tokens compared state by state. The reference token is null when sentence A has none.</summary>
public sealed record RunLayersResult(
    ModelIdentity Model, TokenItem TokenA, TokenItem TokenB, TokenItem? Reference, IReadOnlyList<StateComparison> States);
