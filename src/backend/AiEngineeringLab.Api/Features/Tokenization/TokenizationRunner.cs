using System.Reflection;
using AiEngineeringLab.Api.Http;
using Microsoft.ML.Tokenizers;

namespace AiEngineeringLab.Api.Features.Tokenization;

public sealed record TokenizationOutcome(TokenizationResponse? Response, IReadOnlyList<LabError> Errors)
{
    public bool IsValid => Response is not null;
}

/// <summary>Validates a request, encodes the text with the real tokenizer and builds the response.</summary>
public static class TokenizationRunner
{
    public const string CountingUnit = "utf16-code-unit";
    public const string EncodingName = "o200k_base";

    // One instance for the whole application, as Microsoft Learn recommends ("cache and reuse the
    // tokenizer instance"). The vocabulary comes from the Microsoft.ML.Tokenizers.Data.O200kBase package,
    // so nothing is downloaded at runtime. No normalizer and no extra special tokens: the text is encoded
    // as received. Concurrent use is covered by TokenizationRunnerTests.
    private static readonly Lazy<TiktokenTokenizer> SharedTokenizer =
        new(() => TiktokenTokenizer.CreateForEncoding(EncodingName));

    /// <summary>
    /// The tokenizer that actually ran and the library that provides it, for example
    /// "Tiktoken (Microsoft.ML.Tokenizers 3.0.0)". The library contains several tokenizers, so its name alone
    /// would not tell the learner which tokenizer produced the tokens.
    /// </summary>
    public static readonly string TokenizerName = DescribeTokenizer();

    public static TiktokenTokenizer Tokenizer => SharedTokenizer.Value;

    public static TokenizationOutcome Run(TokenizationRequest request)
    {
        var errors = TokenizationValidator.Validate(request);
        if (errors.Count > 0) return new TokenizationOutcome(null, errors);

        var text = request.Text!;
        var tokens = Encode(text);

        return new TokenizationOutcome(
            new TokenizationResponse(TokenizerName, EncodingName, CountingUnit, tokens, new TokenizationMetrics(text.Length, tokens.Count)),
            []);
    }

    /// <summary>
    /// The complete, ordered token sequence. Every ID the tokenizer produces is kept; none is merged or dropped.
    /// </summary>
    public static IReadOnlyList<TokenItem> Encode(string text)
    {
        var encoded = Tokenizer.EncodeToTokens(text, out _);
        var items = new TokenItem[encoded.Count];

        for (var i = 0; i < encoded.Count; i++)
        {
            items[i] = new TokenItem(i, encoded[i].Id, ValueOf(text, encoded[i]));
        }

        return items;
    }

    /// <summary>
    /// The token's slice of the text, but only when decoding the token ID alone gives exactly that slice.
    /// A token that holds only some bytes of a character (for example part of an emoji) decodes to the
    /// replacement character U+FFFD, and the library reports the whole character as its value for more
    /// than one token. In that case the value is null rather than invented text.
    /// </summary>
    private static string? ValueOf(string text, EncodedToken token)
    {
        var (offset, length) = token.Offset.GetOffsetAndLength(text.Length);
        var slice = text.Substring(offset, length);
        var decoded = Tokenizer.Decode([token.Id]);
        return decoded == slice ? slice : null;
    }

    private static string DescribeTokenizer()
    {
        var assembly = typeof(TiktokenTokenizer).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "unknown";
        // The informational version may end with "+<commit>"; keep only the package version.
        var plus = version.IndexOf('+');
        return $"Tiktoken ({assembly.GetName().Name} {(plus >= 0 ? version[..plus] : version)})";
    }
}
