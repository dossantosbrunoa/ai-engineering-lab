using AiEngineeringLab.Api.Features.Vectorization.Domain;
using AiEngineeringLab.Api.Features.Vectorization.Endpoints;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.Vectorization.Application;

/// <summary>
/// Validates a vectorization request and returns every independent problem at once, in a fixed order:
/// documents (at most one error each), then the strategy, then the N-grams size. There are never more than
/// seven errors: one for each of the six documents, plus one about the strategy or the size.
/// </summary>
public static class VectorizationValidator
{
    // Educational safeguards that keep the result small enough to read, not limits of the algorithms.
    private const int MaxDocuments = 6;
    private const int MaxDocumentLength = 60;
    private const int MinNgramSize = 2;
    private const int MaxNgramSize = 3;

    public static IReadOnlyList<LabError> Validate(VectorizationRequest request)
    {
        var errors = new List<LabError>();
        ValidateDocuments(request.Documents, errors);
        ValidateStrategy(request, errors);
        return errors;
    }

    private static void ValidateDocuments(IReadOnlyList<string?>? documents, List<LabError> errors)
    {
        if (documents is null || documents.Count == 0)
        {
            errors.Add(new(VectorizationErrorCodes.DocumentsRequired, "documents"));
            return;
        }

        // Stop here: a body below 1 MiB can hold about 200,000 invalid documents, and one error for each
        // would make a very large response.
        if (documents.Count > MaxDocuments)
        {
            errors.Add(new(VectorizationErrorCodes.TooManyDocuments, "documents", Parameters(
                ("max", MaxDocuments), ("actual", documents.Count))));
            return;
        }

        for (var i = 0; i < documents.Count; i++)
        {
            if (ValidateDocument(documents[i], i) is { } error) errors.Add(error);
        }
    }

    private static LabError? ValidateDocument(string? document, int index)
    {
        // Zero-based, like the JSON array; the page shows the document number, which starts at 1.
        var field = $"documents[{index}]";

        if (string.IsNullOrWhiteSpace(document))
        {
            return new(VectorizationErrorCodes.DocumentRequired, field, Parameters(("index", index)));
        }

        if (document.Length > MaxDocumentLength)
        {
            return new(VectorizationErrorCodes.DocumentTooLong, field, Parameters(
                ("index", index), ("max", MaxDocumentLength), ("actual", document.Length)));
        }

        return IsSupportedUnicode(document)
            ? null
            : new(VectorizationErrorCodes.InvalidUnicode, field, Parameters(("index", index)));
    }

    private static void ValidateStrategy(VectorizationRequest request, List<LabError> errors)
    {
        if (string.IsNullOrWhiteSpace(request.Strategy))
        {
            errors.Add(new(VectorizationErrorCodes.StrategyRequired, "strategy"));
            return;
        }

        if (!VectorizationStrategies.All.Contains(request.Strategy))
        {
            errors.Add(new(VectorizationErrorCodes.StrategyUnsupported, "strategy", Parameters(
                ("actual", request.Strategy), ("supported", VectorizationStrategies.All))));
            return;
        }

        // The size only applies to N-grams; the other strategies ignore it.
        if (request.Strategy != VectorizationStrategies.Ngrams) return;

        if (request.NgramSize is not { } size)
        {
            errors.Add(new(VectorizationErrorCodes.NgramSizeRequired, "ngramSize"));
        }
        else if (size is < MinNgramSize or > MaxNgramSize)
        {
            errors.Add(new(VectorizationErrorCodes.NgramSizeOutOfRange, "ngramSize", Parameters(
                ("min", MinNgramSize), ("max", MaxNgramSize), ("actual", size))));
        }
    }

    /// <summary>
    /// False for a lone surrogate (half of a UTF-16 pair, which is not a character) and for U+FFFE.
    /// U+FFFE is valid UTF-16 and valid in JSON, but string.Normalize can throw for it, depending on the
    /// operating system. Rejecting it here gives the same answer everywhere.
    /// </summary>
    public static bool IsSupportedUnicode(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                i++; // A valid pair.
                continue;
            }

            if (char.IsSurrogate(text[i]) || text[i] == '\uFFFE') return false;
        }

        return true;
    }

    private static Dictionary<string, object> Parameters(params (string Key, object Value)[] values) =>
        values.ToDictionary(pair => pair.Key, pair => pair.Value);
}
