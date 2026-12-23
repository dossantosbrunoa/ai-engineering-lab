namespace AiEngineeringLab.Api.Features.Vectorization.Domain;

public static class VectorizationStrategies
{
    public const string BagOfWords = "bagOfWords";
    public const string Ngrams = "ngrams";
    public const string Tfidf = "tfidf";

    public static readonly IReadOnlyList<string> All = [BagOfWords, Ngrams, Tfidf];
}
