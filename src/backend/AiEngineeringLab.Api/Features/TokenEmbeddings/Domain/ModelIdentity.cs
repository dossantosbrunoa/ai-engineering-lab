namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

/// <summary>Which model produced the result, and how much of it runs (8 of 28 layers).</summary>
public sealed record ModelIdentity(string Name, string Revision, int LayersRun, int LayersTotal, int Dimension);
