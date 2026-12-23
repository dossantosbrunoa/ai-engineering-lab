using Microsoft.ML.Tokenizers;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

/// <summary>
/// Qwen's own tokenizer, built with Microsoft.ML.Tokenizers from the model folder by <c>QwenTokenizerLoader</c>
/// (LAB-007 specification, "Backend design"). It is a byte-level BPE tokenizer: vocab.json and merges.txt, Qwen's
/// pre-tokenization rule, NFC normalization and the 26 added tokens. There is no beginning-of-text token
/// (add_bos_token is false), so position 0 is the first token of the text. One instance per model folder is created
/// and reused.
/// </summary>
public sealed class QwenTokenizer
{
    /// <summary>
    /// Copied verbatim from tokenizer.json (pre_tokenizer.pretokenizers[0].pattern.Regex). <c>QwenTokenizerLoader</c>
    /// checks that the model folder uses exactly this rule.
    /// </summary>
    public const string PreTokenizerPattern =
        @"(?i:'s|'t|'re|'ve|'m|'ll|'d)|[^\r\n\p{L}\p{N}]?\p{L}+|\p{N}| ?[^\s\p{L}\p{N}]+[\r\n]*|\s*[\r\n]+|\s+(?!\S)|\s+";

    private readonly BpeTokenizer tokenizer;

    public QwenTokenizer(BpeTokenizer tokenizer) => this.tokenizer = tokenizer;

    /// <summary>
    /// The text after NFC normalization and its tokens. Offsets refer to the normalized text. Text that spells an
    /// added token, such as &lt;|endoftext|&gt;, becomes that token's ID, as the library encodes it (the same policy
    /// as LAB-006).
    /// </summary>
    public SentenceTokens Encode(string text)
    {
        var encoded = tokenizer.EncodeToTokens(text, out var normalized);
        var normalizedText = normalized ?? text;
        var items = new TokenItem[encoded.Count];
        for (var i = 0; i < encoded.Count; i++)
        {
            items[i] = new TokenItem(i, encoded[i].Id, ValueOf(normalizedText, encoded[i]));
        }
        return new SentenceTokens(normalizedText, items);
    }

    public string Decode(IEnumerable<int> ids) => tokenizer.Decode(ids);

    /// <summary>
    /// The token's slice of the text, but only when decoding the ID alone gives exactly that slice. A token that holds
    /// only some bytes of a character decodes to the replacement character, so its value is null rather than invented
    /// text (LAB-006's rule).
    /// </summary>
    private string? ValueOf(string text, EncodedToken token)
    {
        var (offset, length) = token.Offset.GetOffsetAndLength(text.Length);
        var slice = text.Substring(offset, length);
        return tokenizer.Decode([token.Id]) == slice ? slice : null;
    }
}
