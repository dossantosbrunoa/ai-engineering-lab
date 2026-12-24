namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>Warnings about data the runtime reported incompletely. The page translates them.</summary>
public static class InferenceWarnings
{
    public const string ReplacementCharacter = "replacementCharacter";
    public const string EmptyPiece = "emptyPiece";
    public const string AmbiguousSelection = "ambiguousSelection";
    public const string InvalidProbability = "invalidProbability";
    public const string CountMismatch = "countMismatch";
}
