namespace AiEngineeringLab.Domain.Chunking;

public static class ChunkingStrategies
{
    public const string Fixed = "fixed";
    public const string Paragraph = "paragraph";
    public const string Sentence = "sentence";

    public static readonly IReadOnlyList<string> All = [Fixed, Paragraph, Sentence];
}
