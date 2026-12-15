using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.ML.Tokenizers;
using static AiEngineeringLab.Api.Features.TokenEmbeddings.ModelFilesException;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings;

/// <summary>
/// Qwen's own tokenizer, built with Microsoft.ML.Tokenizers from the model folder (LAB-007 specification,
/// "Backend design"). It is a byte-level BPE tokenizer: vocab.json and merges.txt, Qwen's pre-tokenization rule,
/// NFC normalization and the 26 added tokens. There is no beginning-of-text token (add_bos_token is false), so
/// position 0 is the first token of the text. One instance per model folder is created and reused.
/// </summary>
public sealed class QwenTokenizer
{
    /// <summary>
    /// Copied verbatim from tokenizer.json (pre_tokenizer.pretokenizers[0].pattern.Regex). <see cref="Load"/> checks
    /// that the model folder uses exactly this rule.
    /// </summary>
    public const string PreTokenizerPattern =
        @"(?i:'s|'t|'re|'ve|'m|'ll|'d)|[^\r\n\p{L}\p{N}]?\p{L}+|\p{N}| ?[^\s\p{L}\p{N}]+[\r\n]*|\s*[\r\n]+|\s+(?!\S)|\s+";

    private readonly BpeTokenizer tokenizer;

    private QwenTokenizer(BpeTokenizer tokenizer) => this.tokenizer = tokenizer;

    public static QwenTokenizer Load(string directory)
    {
        var (pattern, normalizer) = ReadTokenizerJson(Path.Combine(directory, "tokenizer.json"));
        if (pattern != PreTokenizerPattern || normalizer != "NFC")
            throw Invalid(Reasons.Tokenizer, "tokenizer.json does not use Qwen's pre-tokenization rule and NFC normalization.");

        var specialTokens = ReadAddedTokens(Path.Combine(directory, "tokenizer_config.json"));
        var options = new BpeOptions(Path.Combine(directory, "vocab.json"), Path.Combine(directory, "merges.txt"))
        {
            ByteLevel = true,
            PreTokenizer = new RegexPreTokenizer(new Regex(PreTokenizerPattern, RegexOptions.Compiled), specialTokens),
            Normalizer = new NfcNormalizer(),
            SpecialTokens = specialTokens,
        };
        try
        {
            return new QwenTokenizer(BpeTokenizer.Create(options));
        }
        catch (Exception exception) when (exception is not ModelFilesException)
        {
            throw Invalid(Reasons.Tokenizer, $"The tokenizer files cannot be read ({exception.GetType().Name}).");
        }
    }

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

    private static (string? Pattern, string? Normalizer) ReadTokenizerJson(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);
            var root = document.RootElement;
            var normalizer = root.GetProperty("normalizer").GetProperty("type").GetString();
            var pattern = root.GetProperty("pre_tokenizer").GetProperty("pretokenizers")[0]
                .GetProperty("pattern").GetProperty("Regex").GetString();
            return (pattern, normalizer);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException)
        {
            throw Invalid(Reasons.Tokenizer, "tokenizer.json does not have the expected layout.");
        }
    }

    /// <summary>
    /// All added tokens, from tokenizer_config.json (added_tokens_decoder). tokenizer.json lists only 22 of the 26:
    /// &lt;tool_response&gt;, &lt;/tool_response&gt;, &lt;think&gt; and &lt;/think&gt; are only here.
    /// </summary>
    private static Dictionary<string, int> ReadAddedTokens(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);
            var tokens = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in document.RootElement.GetProperty("added_tokens_decoder").EnumerateObject())
            {
                tokens[entry.Value.GetProperty("content").GetString()!] = int.Parse(entry.Name, System.Globalization.CultureInfo.InvariantCulture);
            }
            return tokens;
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            throw Invalid(Reasons.Tokenizer, "tokenizer_config.json does not have the expected layout.");
        }
    }

    /// <summary>Unicode normalization form C, as tokenizer.json declares ("normalizer": {"type": "NFC"}).</summary>
    private sealed class NfcNormalizer : Normalizer
    {
        public override string Normalize(string original) => original.Normalize(NormalizationForm.FormC);

        public override string Normalize(ReadOnlySpan<char> original) => original.ToString().Normalize(NormalizationForm.FormC);
    }
}
