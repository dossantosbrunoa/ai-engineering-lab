namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>Stable values of the CORPUS_INVALID reason parameter.</summary>
public static class CorpusInvalidReasons
{
    public const string Manifest = "manifest";
    public const string Checksum = "checksum";
    public const string Line = "line";
    public const string Duplicate = "duplicate";
    public const string Language = "language";
    public const string Count = "count";
}
