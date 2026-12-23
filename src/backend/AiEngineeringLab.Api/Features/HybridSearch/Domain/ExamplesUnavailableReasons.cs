namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>Stable values of <c>examplesUnavailable</c>: why the example searches cannot be offered or measured.</summary>
public static class ExamplesUnavailableReasons
{
    public const string Missing = "missing";
    public const string Invalid = "invalid";
    public const string CorpusMismatch = "corpusMismatch";
    public const string UnknownPassage = "unknownPassage";
    public const string CollectionNotReady = "collectionNotReady";
}
