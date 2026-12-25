namespace AiEngineeringLab.Application.UseCases.TokenEmbeddings;

/// <summary>The two sentences, as typed, and the position of the selected token in each one.</summary>
public sealed record SelectionInput(string? TextA, string? TextB, int? PositionA, int? PositionB);
