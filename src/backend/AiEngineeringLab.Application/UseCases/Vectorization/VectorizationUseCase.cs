using AiEngineeringLab.Application.Errors;
using AiEngineeringLab.Domain.Vectorization;

namespace AiEngineeringLab.Application.UseCases.Vectorization;

/// <summary>
/// Validates the input, runs the steps of the selected strategy (<see cref="TextVectorizer"/>) and returns the vectors.
/// </summary>
public sealed class VectorizationUseCase
{
    public Outcome<VectorizationResult> Run(VectorizationInput input)
    {
        var errors = VectorizationValidator.Validate(input);
        if (errors.Count > 0) return Outcome<VectorizationResult>.Failure(errors);

        var strategy = input.Strategy!;
        var ngramSize = strategy == VectorizationStrategies.Ngrams ? input.NgramSize : null;

        // A term is a single word in Bag of Words and TF-IDF, and a sequence of words in N-grams.
        var wordsPerTerm = ngramSize ?? 1;
        var termsByDocument = input.Documents!
            .Select(document => TextVectorizer.BuildTerms(TextVectorizer.ExtractWords(document!), wordsPerTerm))
            .ToArray();

        var vocabulary = TextVectorizer.BuildVocabulary(termsByDocument);
        var counts = termsByDocument.Select(terms => TextVectorizer.CountTerms(terms, vocabulary)).ToArray();
        var termCount = termsByDocument.Sum(terms => terms.Count);

        if (strategy != VectorizationStrategies.Tfidf)
        {
            // The counts are the vectors.
            var vectors = counts.Select(count => count.Select(value => (double)value).ToArray()).ToArray();
            return Outcome<VectorizationResult>.Success(
                new VectorizationResult(strategy, ngramSize, vocabulary, vectors, null, null, null, termCount));
        }

        var documentFrequencies = TextVectorizer.CountDocumentsWithTerm(counts, vocabulary.Count);
        var idf = documentFrequencies.Select(frequency => TextVectorizer.CalculateIdf(counts.Length, frequency)).ToArray();
        var weights = counts.Select(count => TextVectorizer.CalculateWeights(count, idf)).ToArray();

        return Outcome<VectorizationResult>.Success(
            new VectorizationResult(strategy, ngramSize, vocabulary, weights, counts, documentFrequencies, idf, termCount));
    }
}
