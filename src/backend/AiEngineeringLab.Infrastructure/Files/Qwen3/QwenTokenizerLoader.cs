using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AiEngineeringLab.Application.UseCases.TokenEmbeddings;
using AiEngineeringLab.Domain.TokenEmbeddings;
using Microsoft.ML.Tokenizers;
using static AiEngineeringLab.Application.UseCases.TokenEmbeddings.ModelFilesException;

namespace AiEngineeringLab.Infrastructure.Files.Qwen3;

/// <summary>
/// Builds <see cref="QwenTokenizer"/> from the files of the model folder, after checking that they use the rules the lab
/// expects.
/// </summary>
public static class QwenTokenizerLoader
{
    public static QwenTokenizer Load(string directory)
    {
        var (pattern, normalizer) = ReadTokenizerJson(Path.Combine(directory, "tokenizer.json"));
        if (pattern != QwenTokenizer.PreTokenizerPattern || normalizer != "NFC")
            throw Invalid(Reasons.Tokenizer, "tokenizer.json does not use Qwen's pre-tokenization rule and NFC normalization.");

        var specialTokens = ReadAddedTokens(Path.Combine(directory, "tokenizer_config.json"));
        var options = new BpeOptions(Path.Combine(directory, "vocab.json"), Path.Combine(directory, "merges.txt"))
        {
            ByteLevel = true,
            PreTokenizer = new RegexPreTokenizer(new Regex(QwenTokenizer.PreTokenizerPattern, RegexOptions.Compiled), specialTokens),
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
