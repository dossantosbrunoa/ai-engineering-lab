namespace AiEngineeringLab.Api.Features.Vectorization;

// HTTP JSON contracts for POST /api/labs/vectorization/run. Property names are serialized in camelCase.
// Text lengths are UTF-16 code units (the unit of string.Length in .NET and JavaScript).

/// <summary><c>NgramSize</c> only applies to the N-grams strategy; the other strategies ignore it.</summary>
public sealed record VectorizationRequest(IReadOnlyList<string?>? Documents, string? Strategy, int? NgramSize);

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
    VectorizationMetrics Metrics);

public static class VectorizationStrategies
{
    public const string BagOfWords = "bagOfWords";
    public const string Ngrams = "ngrams";
    public const string Tfidf = "tfidf";

    public static readonly IReadOnlyList<string> All = [BagOfWords, Ngrams, Tfidf];
}

/// <summary>Educational safeguards that keep the result small enough to read, not limits of the algorithms.</summary>
public static class VectorizationLimits
{
    public const int MaxDocuments = 6;
    public const int MaxDocumentLength = 60;
    public const int MinNgramSize = 2;
    public const int MaxNgramSize = 3;
    public const long MaxRequestBodyBytes = 1_048_576; // 1 MiB, the same transport limit as the other labs.
}

public static class VectorizationErrorCodes
{
    public const string DocumentsRequired = "DOCUMENTS_REQUIRED";
    public const string TooManyDocuments = "TOO_MANY_DOCUMENTS";
    public const string DocumentRequired = "DOCUMENT_REQUIRED";
    public const string DocumentTooLong = "DOCUMENT_TOO_LONG";
    public const string InvalidUnicode = "INVALID_UNICODE";
    public const string StrategyRequired = "STRATEGY_REQUIRED";
    public const string StrategyUnsupported = "STRATEGY_UNSUPPORTED";
    public const string NgramSizeRequired = "NGRAM_SIZE_REQUIRED";
    public const string NgramSizeOutOfRange = "NGRAM_SIZE_OUT_OF_RANGE";
    public const string VectorizationFailed = "VECTORIZATION_FAILED";
}
