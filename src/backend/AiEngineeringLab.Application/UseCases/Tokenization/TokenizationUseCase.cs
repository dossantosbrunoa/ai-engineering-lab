using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Domain.Tokenization;

namespace AiEngineeringLab.Application.UseCases.Tokenization;

/// <summary>Validates the input and encodes the text with the real tokenizer.</summary>
public sealed class TokenizationUseCase
{
    public Outcome<TokenizationResult> Run(TokenizationInput input)
    {
        var errors = TokenizationValidator.Validate(input);
        if (errors.Count > 0) return Outcome<TokenizationResult>.Failure(errors);

        var text = input.Text!;
        return Outcome<TokenizationResult>.Success(new TokenizationResult(TextTokenizer.Encode(text), text.Length));
    }
}
