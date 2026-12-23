namespace AiEngineeringLab.Api.Features.Chunking.Domain;

/// <summary>A half-open range [Start, End) of positions in the source text.</summary>
public readonly record struct SourceSpan(int Start, int End)
{
    public int Length => End - Start;
}
