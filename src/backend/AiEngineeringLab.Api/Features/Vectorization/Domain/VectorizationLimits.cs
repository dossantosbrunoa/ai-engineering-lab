namespace AiEngineeringLab.Api.Features.Vectorization.Domain;

/// <summary>Educational safeguards that keep the result small enough to read, not limits of the algorithms.</summary>
public static class VectorizationLimits
{
    public const int MaxDocuments = 6;
    public const int MaxDocumentLength = 60;
    public const int MinNgramSize = 2;
    public const int MaxNgramSize = 3;
    public const long MaxRequestBodyBytes = 1_048_576; // 1 MiB, the same transport limit as the other labs.
}
