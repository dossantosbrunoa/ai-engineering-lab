namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

public static class VectorIndexRules
{
    /// <summary>
    /// True when an index was built from the records stored now, with the settings the lab uses for that many records.
    /// <paramref name="builtFrom"/> is the number of records it was built from.
    /// </summary>
    public static bool IsCurrent(string method, int builtFrom, int? lists, int? m, int? efConstruction, int records) =>
        builtFrom == records &&
        (method == VectorSearchMethods.IvfFlat
            ? lists == VectorSearchLimits.IvfflatListsFor(records)
            : m == VectorSearchLimits.HnswM && efConstruction == VectorSearchLimits.HnswEfConstruction);
}
