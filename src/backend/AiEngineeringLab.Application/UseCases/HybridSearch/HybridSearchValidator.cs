using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Application.UseCases.HybridSearch;

/// <summary>
/// Checks each search request before anything touches the database or Ollama (LAB-004's rules). The text is never
/// changed: no trimming, normalization or translation.
/// </summary>
public static class HybridSearchValidator
{
    public static readonly IReadOnlyList<int> AllowedK = [5, 10];

    /// <summary>At most one error about the search text (<see cref="SearchTextRules"/>).</summary>
    public static IReadOnlyList<LabError> ValidateText(string? text) => SearchTextRules.Violation(text) switch
    {
        null => [],
        HybridSearchErrorCodes.TextTooLong =>
            [new(HybridSearchErrorCodes.TextTooLong, "text", Parameters(("maxLength", SearchTextRules.MaxTextLength), ("actual", text!.Length)))],
        var code => [new(code, "text")],
    };

    public static IReadOnlyList<LabError> ValidateSearch(SearchInput input)
    {
        var errors = new List<LabError>(ValidateText(input.Text));
        if (input.K is not { } k || !AllowedK.Contains(k))
        {
            errors.Add(new(HybridSearchErrorCodes.KOutOfRange, "k", Parameters(("allowed", AllowedK))));
        }

        return errors;
    }

    private static Dictionary<string, object> Parameters(params (string Key, object Value)[] values) =>
        values.ToDictionary(value => value.Key, value => value.Value);
}
