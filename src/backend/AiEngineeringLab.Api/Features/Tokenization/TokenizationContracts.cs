using AiEngineeringLab.Application.UseCases.Tokenization;
using AiEngineeringLab.Domain.Text;
using AiEngineeringLab.Domain.Tokenization;

namespace AiEngineeringLab.Api.Features.Tokenization;

// HTTP JSON contracts for POST /api/labs/tokenization/run. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record TokenizationRequest(string? Text)
{
    public TokenizationInput ToInput() => new(Text);
}

public sealed record TokenizationMetrics(int TextLength, int TokenCount);

public sealed record TokenizationResponse(
    string Tokenizer,
    string Encoding,
    string CountingUnit,
    IReadOnlyList<TokenItem> Tokens,
    TokenizationMetrics Metrics)
{
    public static TokenizationResponse From(TokenizationResult result) => new(
        TextTokenizer.TokenizerName, TextTokenizer.EncodingName, Utf16Text.CountingUnit, result.Tokens,
        new TokenizationMetrics(result.TextLength, result.Tokens.Count));
}
