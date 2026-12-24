using AiEngineeringLab.Api.Features.Tokenization.Application.Results;
using AiEngineeringLab.Api.Features.Tokenization.Domain;
using AiEngineeringLab.Api.Features.Tokenization.Endpoints;

namespace AiEngineeringLab.Api.Features.Tokenization.Application;

/// <summary>Validates a request, encodes the text with the real tokenizer and builds the response.</summary>
public static class TokenizationRunner
{
    public const string CountingUnit = "utf16-code-unit";

    public static TokenizationOutcome Run(TokenizationRequest request)
    {
        var errors = TokenizationValidator.Validate(request);
        if (errors.Count > 0) return new TokenizationOutcome(null, errors);

        var text = request.Text!;
        var tokens = TextTokenizer.Encode(text);

        return new TokenizationOutcome(
            new TokenizationResponse(TextTokenizer.TokenizerName, TextTokenizer.EncodingName, CountingUnit, tokens, new TokenizationMetrics(text.Length, tokens.Count)),
            []);
    }
}
