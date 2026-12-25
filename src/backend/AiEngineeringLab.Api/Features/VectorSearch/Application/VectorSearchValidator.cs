using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using AiEngineeringLab.Api.Features.VectorSearch.Endpoints;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Api.Features.VectorSearch.Application;

/// <summary>
/// Checks each request before anything touches the database or Ollama. Texts are never changed: no trimming,
/// normalization or translation. Checks that need stored data (an index that is not ready, too few records, probes
/// above the lists of the current index) happen later, in the services.
/// </summary>
public static class VectorSearchValidator
{
    /// <summary>The limit validated in LAB-003 for the same model; it keeps the search text inside the model's input limit.</summary>
    public const int MaxTextLength = 600;

    public static readonly IReadOnlyList<int> AllowedK = [5, 10, 20];

    public const int DefaultEfSearch = 40;
    public const int MaxEfSearch = 200;

    /// <summary>
    /// A first bound of "lists searched", checked before the index is read. The search then checks the lists of the
    /// actual index (4 for the shared corpus) and reports that as the maximum.
    /// </summary>
    public const int MaxIvfflatLists = 100;

    public const int DefaultProbes = 1;

    /// <summary>The search text: required, at most 600 UTF-16 code units, and made of whole characters.</summary>
    public static IReadOnlyList<LabError> ValidateText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [new(VectorSearchErrorCodes.TextRequired, "text")];

        if (text.Length > MaxTextLength)
        {
            return [new(VectorSearchErrorCodes.TextTooLong, "text", Parameters(("maxLength", MaxTextLength), ("actual", text.Length)))];
        }

        return HasLoneSurrogate(text) ? [new(VectorSearchErrorCodes.InvalidText, "text")] : [];
    }

    /// <summary>
    /// Validates the search text and settings. The search effort must be at least K: an HNSW search keeps that many
    /// candidates, so a smaller value returns fewer than K neighbors. Nothing is filtered out of the results, because
    /// the search text is not a stored record.
    /// </summary>
    public static IReadOnlyList<LabError> ValidateSearch(SearchRequest request)
    {
        var errors = new List<LabError>(ValidateText(request.Text));

        if (request.K is not { } k || !AllowedK.Contains(k))
        {
            errors.Add(new(VectorSearchErrorCodes.KOutOfRange, "k", Parameters(("allowed", AllowedK))));
            return errors;
        }

        var methods = request.Methods;
        if (methods is not { Count: > 0 } || methods.Any(method => !VectorSearchMethods.All.Contains(method)) || methods.Distinct().Count() != methods.Count)
        {
            errors.Add(new(VectorSearchErrorCodes.InvalidMethod, "methods", Parameters(("allowed", VectorSearchMethods.All))));
            return errors;
        }

        if (methods.Contains(VectorSearchMethods.Hnsw) && request.EfSearch is { } efSearch &&
            (efSearch < k || efSearch > MaxEfSearch))
        {
            errors.Add(new(VectorSearchErrorCodes.SearchEffortOutOfRange, "efSearch", Parameters(("min", k), ("max", MaxEfSearch))));
        }

        // A first bound only: the search checks the lists of the actual index, which is 4 for the shared corpus.
        if (methods.Contains(VectorSearchMethods.IvfFlat) && request.Probes is { } probes && (probes < 1 || probes > MaxIvfflatLists))
        {
            errors.Add(new(VectorSearchErrorCodes.ProbesOutOfRange, "probes", Parameters(("min", 1), ("max", MaxIvfflatLists))));
        }

        return errors;
    }

    /// <summary>The search effort used for a request: the one given, or the default raised to K when needed.</summary>
    public static int EffectiveEfSearch(SearchRequest request) =>
        request.EfSearch ?? Math.Max(DefaultEfSearch, request.K!.Value);

    /// <summary>True when the text has half of a UTF-16 pair without its other half, which is not a character.</summary>
    public static bool HasLoneSurrogate(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                i++;
                continue;
            }

            if (char.IsSurrogate(text[i])) return true;
        }

        return false;
    }

    private static Dictionary<string, object> Parameters(params (string Key, object Value)[] values) =>
        values.ToDictionary(value => value.Key, value => value.Value);
}
