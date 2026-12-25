using AiEngineeringLab.Domain.TokenEmbeddings;

namespace AiEngineeringLab.Application.UseCases.TokenEmbeddings;

/// <summary>The rows of the embedding table of the two selected tokens, whole, and how they differ.</summary>
public sealed record CompareRowsResult(
    ModelIdentity Model, TokenItem TokenA, TokenItem TokenB, float[] RowA, float[] RowB, VectorComparison Comparison);
