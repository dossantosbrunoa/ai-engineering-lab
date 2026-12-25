using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Endpoints;
using AiEngineeringLab.Application.Errors;
using static AiEngineeringLab.Api.Features.TokenEmbeddings.Domain.TokenEmbeddingsErrorCodes;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Application;

/// <summary>
/// The checks of a request, in the order they run: the texts, then the number of tokens, then the selected positions.
/// The last two need the sentences already tokenized.
/// </summary>
public static class TokenEmbeddingsValidator
{
    /// <summary>Raw text bound per sentence, checked before tokenization (UTF-16 code units).</summary>
    public const int MaxTextLength = 400;

    /// <summary>Checks done before tokenization, so they never need the model files.</summary>
    public static IReadOnlyList<LabError> ValidateTexts(string? textA, string? textB)
    {
        var errors = new List<LabError>();
        CheckText(textA, "textA", errors);
        CheckText(textB, "textB", errors);
        return errors;
    }

    public static IReadOnlyList<LabError> ValidateCounts(SentenceTokens a, SentenceTokens b)
    {
        var errors = new List<LabError>();
        CheckCount(a, "textA", errors);
        CheckCount(b, "textB", errors);
        return errors;
    }

    /// <summary>
    /// The selected positions must exist. To run the layers, they must also not be position 0 and must hold the same
    /// token ID.
    /// </summary>
    public static IReadOnlyList<LabError> ValidateSelection(SelectionRequest request, SentenceTokens a, SentenceTokens b, bool forLayers)
    {
        var errors = new List<LabError>();
        CheckPosition(request.PositionA, a, "positionA", forLayers, errors);
        CheckPosition(request.PositionB, b, "positionB", forLayers, errors);
        if (errors.Count > 0 || !forLayers) return errors;

        var (idA, idB) = (a.Tokens[request.PositionA!.Value].Id, b.Tokens[request.PositionB!.Value].Id);
        if (idA != idB) errors.Add(new LabError(TokenIdsDiffer, null, new Dictionary<string, object> { ["idA"] = idA, ["idB"] = idB }));
        return errors;
    }

    private static void CheckText(string? text, string field, List<LabError> errors)
    {
        if (string.IsNullOrEmpty(text))
        {
            errors.Add(new LabError(TextRequired, field));
        }
        else if (text.Length > MaxTextLength)
        {
            errors.Add(new LabError(TextTooLong, field, new Dictionary<string, object>
            {
                ["max"] = MaxTextLength,
                ["actual"] = text.Length,
            }));
        }
    }

    private static void CheckCount(SentenceTokens sentence, string field, List<LabError> errors)
    {
        if (sentence.Tokens.Count > SentenceTokens.MaxTokens)
        {
            errors.Add(new LabError(TooManyTokens, field, new Dictionary<string, object>
            {
                ["max"] = SentenceTokens.MaxTokens,
                ["actual"] = sentence.Tokens.Count,
            }));
        }
    }

    private static void CheckPosition(int? position, SentenceTokens sentence, string field, bool forLayers, List<LabError> errors)
    {
        if (position is not { } p || p < 0 || p >= sentence.Tokens.Count)
        {
            errors.Add(new LabError(PositionOutOfRange, field, new Dictionary<string, object> { ["max"] = sentence.Tokens.Count - 1 }));
        }
        else if (forLayers && p == 0)
        {
            // Position 0 has nothing before it, so its vectors can never change with context.
            errors.Add(new LabError(PositionZeroNotAllowed, field));
        }
    }
}
