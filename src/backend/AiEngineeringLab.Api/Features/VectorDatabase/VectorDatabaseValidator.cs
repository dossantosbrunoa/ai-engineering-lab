using AiEngineeringLab.Api.Http;

namespace AiEngineeringLab.Api.Features.VectorDatabase;

/// <summary>
/// Checks each request before anything touches the database or Ollama. Texts are never changed: no trimming,
/// normalization or translation. Checks that need stored data (an index that is not ready, too few records, probes
/// above the lists of the current index) happen later, in the services.
/// </summary>
public static class VectorDatabaseValidator
{
    public static IReadOnlyList<LabError> ValidateSeed(SeedRequest request) =>
        request.TargetSize is { } size && VectorDatabaseLimits.TargetSizes.Contains(size)
            ? []
            : [new(VectorDatabaseErrorCodes.InvalidTargetSize, "targetSize", Parameters(("allowed", VectorDatabaseLimits.TargetSizes)))];

    /// <summary>The search text: required, at most 600 UTF-16 code units, and made of whole characters.</summary>
    public static IReadOnlyList<LabError> ValidateText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [new(VectorDatabaseErrorCodes.TextRequired, "text")];

        if (text.Length > VectorDatabaseLimits.MaxTextLength)
        {
            return [new(VectorDatabaseErrorCodes.TextTooLong, "text", Parameters(("maxLength", VectorDatabaseLimits.MaxTextLength), ("actual", text.Length)))];
        }

        return HasLoneSurrogate(text) ? [new(VectorDatabaseErrorCodes.InvalidText, "text")] : [];
    }

    /// <summary>
    /// Validates the search text and settings. The search effort must be at least K: an HNSW search keeps that many
    /// candidates, so a smaller value returns fewer than K neighbors. Nothing is filtered out of the results, because
    /// the search text is not a stored record.
    /// </summary>
    public static IReadOnlyList<LabError> ValidateSearch(SearchRequest request)
    {
        var errors = new List<LabError>(ValidateText(request.Text));

        if (request.K is not { } k || !VectorDatabaseLimits.AllowedK.Contains(k))
        {
            errors.Add(new(VectorDatabaseErrorCodes.KOutOfRange, "k", Parameters(("allowed", VectorDatabaseLimits.AllowedK))));
            return errors;
        }

        var methods = request.Methods;
        if (methods is not { Count: > 0 } || methods.Any(method => !VectorDatabaseMethods.All.Contains(method)) || methods.Distinct().Count() != methods.Count)
        {
            errors.Add(new(VectorDatabaseErrorCodes.InvalidMethod, "methods", Parameters(("allowed", VectorDatabaseMethods.All))));
            return errors;
        }

        if (methods.Contains(VectorDatabaseMethods.Hnsw) && request.EfSearch is { } efSearch &&
            (efSearch < k || efSearch > VectorDatabaseLimits.MaxEfSearch))
        {
            errors.Add(new(VectorDatabaseErrorCodes.SearchEffortOutOfRange, "efSearch", Parameters(("min", k), ("max", VectorDatabaseLimits.MaxEfSearch))));
        }

        // No index has more lists than the largest collection gets; the search checks the lists of the actual index.
        if (methods.Contains(VectorDatabaseMethods.IvfFlat) && request.Probes is { } probes && (probes < 1 || probes > VectorDatabaseLimits.MaxIvfflatLists))
        {
            errors.Add(new(VectorDatabaseErrorCodes.ProbesOutOfRange, "probes", Parameters(("min", 1), ("max", VectorDatabaseLimits.MaxIvfflatLists))));
        }

        return errors;
    }

    /// <summary>The search effort used for a request: the one given, or the default raised to K when needed.</summary>
    public static int EffectiveEfSearch(SearchRequest request) =>
        request.EfSearch ?? Math.Max(VectorDatabaseLimits.DefaultEfSearch, request.K!.Value);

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
