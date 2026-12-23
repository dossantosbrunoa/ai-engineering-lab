using AiEngineeringLab.Api.Features.Tokenization.Domain;

namespace AiEngineeringLab.Api.Features.Tokenization.Endpoints;

// HTTP JSON contracts for POST /api/labs/tokenization/run. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

public sealed record TokenizationRequest(string? Text);

public sealed record TokenizationMetrics(int TextLength, int TokenCount);

public sealed record TokenizationResponse(
    string Tokenizer,
    string Encoding,
    string CountingUnit,
    IReadOnlyList<TokenItem> Tokens,
    TokenizationMetrics Metrics);
