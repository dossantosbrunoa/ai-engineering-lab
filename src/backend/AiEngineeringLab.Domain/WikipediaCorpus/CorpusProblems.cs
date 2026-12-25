namespace AiEngineeringLab.Domain.WikipediaCorpus;

/// <summary>Why the files of the Wikipedia corpus cannot be used: the stable values of the CORPUS_INVALID reason parameter.</summary>
public static class CorpusProblems
{
    public const string InvalidManifest = "manifest";
    public const string InvalidChecksum = "checksum";
    public const string InvalidLine = "line";
    public const string DuplicatePassage = "duplicate";
    public const string InvalidLanguage = "language";
    public const string InvalidCount = "count";
}
