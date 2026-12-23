namespace AiEngineeringLab.Api.Features.Chunking.Domain;

/// <summary>One piece of the source text: <c>Content == text[Start..End)</c>.</summary>
public sealed record Chunk(
    int Index,
    int Start,
    int End,
    int Length,
    int OverlapWithPrevious,
    bool EndsMidWord,
    string Content);
