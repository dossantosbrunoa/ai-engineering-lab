namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

/// <summary>A sentence after NFC normalization (the text the token offsets refer to) and its tokens.</summary>
public sealed record SentenceTokens(string Text, IReadOnlyList<TokenItem> Tokens);
