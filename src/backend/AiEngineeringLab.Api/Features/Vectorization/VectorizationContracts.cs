using AiEngineeringLab.Application.UseCases.Vectorization;

namespace AiEngineeringLab.Api.Features.Vectorization;

// HTTP JSON contracts for POST /api/labs/vectorization/run. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

/// <summary><c>NgramSize</c> only applies to the N-grams strategy; the other strategies ignore it.</summary>
public sealed record VectorizationRequest(IReadOnlyList<string?>? Documents, string? Strategy, int? NgramSize)
{
    public VectorizationInput ToInput() => new(Documents, Strategy, NgramSize);
}

/// <summary><c>TermCount</c> is the number of extracted terms, including repetitions; never a sum of weights.</summary>
public sealed record VectorizationMetrics(int DocumentCount, int VocabularySize, int TermCount);

/// <summary>
/// Every property is always sent; the ones that do not apply to the strategy are null.
/// <c>Vocabulary</c> is in ordinal order, and a term's index is its position in every vector.
/// <c>Vectors</c> has one vector per document, in request order: counts, or TF-IDF weights.
/// <c>TermCounts</c>, <c>DocumentFrequencies</c> and <c>InverseDocumentFrequencies</c> are the values that
/// explain each TF-IDF weight, so they are only sent for that strategy. Numbers are not rounded.
/// </summary>
public sealed record VectorizationResponse(
    string Strategy,
    int? NgramSize,
    IReadOnlyList<string> Vocabulary,
    IReadOnlyList<IReadOnlyList<double>> Vectors,
    IReadOnlyList<IReadOnlyList<int>>? TermCounts,
    IReadOnlyList<int>? DocumentFrequencies,
    IReadOnlyList<double>? InverseDocumentFrequencies,
    VectorizationMetrics Metrics)
{
    public static VectorizationResponse From(VectorizationResult result) => new(
        result.Strategy, result.NgramSize, result.Vocabulary, result.Vectors, result.TermCounts, result.DocumentFrequencies,
        result.InverseDocumentFrequencies, new VectorizationMetrics(result.Vectors.Count, result.Vocabulary.Count, result.TermCount));
}
