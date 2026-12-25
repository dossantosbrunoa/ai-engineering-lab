namespace AiEngineeringLab.Domain.TokenEmbeddings;

/// <summary>One state: 0 is the table row, n (1 to 8) the output of layer n.</summary>
public sealed record StateComparison(
    int State,
    double? Cosine,
    bool ExactlyIdentical,
    double MaxAbsDifference,
    double? ReferenceCosine);
