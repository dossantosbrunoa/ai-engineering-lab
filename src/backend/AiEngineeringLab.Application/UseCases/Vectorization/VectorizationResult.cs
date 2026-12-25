namespace AiEngineeringLab.Application.UseCases.Vectorization;

/// <summary>
/// The vectors of one run, one for each document, in the order of the documents. A term's index in <c>Vocabulary</c> is
/// its position in every vector. The counts and frequencies that explain a weight are null for the strategies that are
/// not TF-IDF. <c>TermCount</c> is the number of extracted terms, including repetitions; never a sum of weights.
/// </summary>
public sealed record VectorizationResult(
    string Strategy,
    int? NgramSize,
    IReadOnlyList<string> Vocabulary,
    IReadOnlyList<IReadOnlyList<double>> Vectors,
    IReadOnlyList<IReadOnlyList<int>>? TermCounts,
    IReadOnlyList<int>? DocumentFrequencies,
    IReadOnlyList<double>? InverseDocumentFrequencies,
    int TermCount);
