using AiEngineeringLab.Domain.Tokenization;

namespace AiEngineeringLab.Application.UseCases.Tokenization;

/// <summary>The tokens of a text, in order, and the length of that text in UTF-16 code units.</summary>
public sealed record TokenizationResult(IReadOnlyList<TokenItem> Tokens, int TextLength);
