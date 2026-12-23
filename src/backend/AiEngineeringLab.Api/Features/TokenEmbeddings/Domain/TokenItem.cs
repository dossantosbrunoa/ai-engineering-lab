namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

/// <summary>
/// One token. Value is the token's slice of the normalized text, or null when the token holds only part of a
/// character (the same rule as LAB-006).
/// </summary>
public sealed record TokenItem(int Position, int Id, string? Value);
