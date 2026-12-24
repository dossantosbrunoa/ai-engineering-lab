namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

/// <summary>A sentence after NFC normalization (the text the token offsets refer to) and its tokens.</summary>
public sealed record SentenceTokens(string Text, IReadOnlyList<TokenItem> Tokens)
{
    /// <summary>Token bound per sentence, checked after tokenization. The input is never truncated.</summary>
    public const int MaxTokens = 32;

    /// <summary>
    /// The reference token of the selected one (LAB-007 specification, "Reference rule"): the nearest position before it
    /// with a different ID, never position 0; otherwise the nearest such position after it; otherwise none.
    /// </summary>
    public TokenItem? ReferenceFor(int selected)
    {
        var id = Tokens[selected].Id;
        for (var p = selected - 1; p >= 1; p--)
        {
            if (Tokens[p].Id != id) return Tokens[p];
        }

        for (var p = selected + 1; p < Tokens.Count; p++)
        {
            if (Tokens[p].Id != id) return Tokens[p];
        }

        return null;
    }
}

/// <summary>
/// One token. Value is the token's slice of the normalized text, or null when the token holds only part of a
/// character (the same rule as LAB-006).
/// </summary>
public sealed record TokenItem(int Position, int Id, string? Value);
