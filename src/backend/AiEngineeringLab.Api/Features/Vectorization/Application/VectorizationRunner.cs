using AiEngineeringLab.Api.Features.Vectorization.Domain;
using AiEngineeringLab.Api.Features.Vectorization.Endpoints;
using AiEngineeringLab.Api.Http;

namespace AiEngineeringLab.Api.Features.Vectorization.Application;

public sealed record VectorizationOutcome(VectorizationResponse? Response, IReadOnlyList<LabError> Errors)
{
    public bool IsValid => Response is not null;
}

/// <summary>
/// Validates a request, runs the steps of the selected strategy (<see cref="TextVectorizer"/>) and builds the
/// response.
/// </summary>
public static class VectorizationRunner
{
    public static VectorizationOutcome Run(VectorizationRequest request)
    {
        var errors = VectorizationValidator.Validate(request);
        if (errors.Count > 0) return new VectorizationOutcome(null, errors);

        var strategy = request.Strategy!;
        var ngramSize = strategy == VectorizationStrategies.Ngrams ? request.NgramSize : null;

        // A term is a single word in Bag of Words and TF-IDF, and a sequence of words in N-grams.
        var wordsPerTerm = ngramSize ?? 1;
        var termsByDocument = request.Documents!
            .Select(document => TextVectorizer.BuildTerms(TextVectorizer.ExtractWords(document!), wordsPerTerm))
            .ToArray();

        var vocabulary = TextVectorizer.BuildVocabulary(termsByDocument);
        var counts = termsByDocument.Select(terms => TextVectorizer.CountTerms(terms, vocabulary)).ToArray();
        var metrics = new VectorizationMetrics(
            termsByDocument.Length, vocabulary.Count, termsByDocument.Sum(terms => terms.Count));

        if (strategy != VectorizationStrategies.Tfidf)
        {
            // The counts are the vectors.
            var vectors = counts.Select(count => count.Select(value => (double)value).ToArray()).ToArray();
            return new VectorizationOutcome(
                new VectorizationResponse(strategy, ngramSize, vocabulary, vectors, null, null, null, metrics), []);
        }

        var documentFrequencies = TextVectorizer.CountDocumentsWithTerm(counts, vocabulary.Count);
        var idf = documentFrequencies.Select(frequency => TextVectorizer.CalculateIdf(counts.Length, frequency)).ToArray();
        var weights = counts.Select(count => TextVectorizer.CalculateWeights(count, idf)).ToArray();

        return new VectorizationOutcome(
            new VectorizationResponse(strategy, ngramSize, vocabulary, weights, counts, documentFrequencies, idf, metrics), []);
    }
}
