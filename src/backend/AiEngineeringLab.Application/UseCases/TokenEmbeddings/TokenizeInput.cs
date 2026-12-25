namespace AiEngineeringLab.Application.UseCases.TokenEmbeddings;

/// <summary>The two sentences, as typed.</summary>
public sealed record TokenizeInput(string? TextA, string? TextB);
