namespace AiEngineeringLab.Api.Features.Tokenization.Domain;

/// <summary>
/// One token of the encoded sequence, in order.
/// <c>Value</c> is the exact text of this token, or null when the token holds only part of a character
/// (for example one of the byte pieces of an emoji) and cannot be shown as text on its own.
/// </summary>
public sealed record TokenItem(int Index, int Id, string? Value);
