using System.Globalization;
using System.Text;
using AiEngineeringLab.Api.Http;

namespace AiEngineeringLab.Api.Features.Vectorization;

public sealed record VectorizationOutcome(VectorizationResponse? Response, IReadOnlyList<LabError> Errors)
{
    public bool IsValid => Response is not null;
}

/// <summary>
/// Validates a request and turns each document into a vector. The steps are the same for every strategy:
/// documents → words → terms → vocabulary → counts. TF-IDF then turns the counts into weights.
/// These are simplified educational implementations; other tools use other rules and formulas.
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
            .Select(document => BuildTerms(ExtractWords(document!), wordsPerTerm))
            .ToArray();

        var vocabulary = BuildVocabulary(termsByDocument);
        var counts = termsByDocument.Select(terms => CountTerms(terms, vocabulary)).ToArray();
        var metrics = new VectorizationMetrics(
            termsByDocument.Length, vocabulary.Count, termsByDocument.Sum(terms => terms.Count));

        if (strategy != VectorizationStrategies.Tfidf)
        {
            // The counts are the vectors.
            var vectors = counts.Select(count => count.Select(value => (double)value).ToArray()).ToArray();
            return new VectorizationOutcome(
                new VectorizationResponse(strategy, ngramSize, vocabulary, vectors, null, null, null, metrics), []);
        }

        var documentFrequencies = CountDocumentsWithTerm(counts, vocabulary.Count);
        var idf = documentFrequencies.Select(frequency => CalculateIdf(counts.Length, frequency)).ToArray();
        var weights = counts.Select(count => CalculateWeights(count, idf)).ToArray();

        return new VectorizationOutcome(
            new VectorizationResponse(strategy, ngramSize, vocabulary, weights, counts, documentFrequencies, idf, metrics), []);
    }

    /// <summary>
    /// The words of a document, in order and in lowercase. A word starts with a letter or a decimal digit and
    /// continues with letters, decimal digits or combining marks (such as a separate accent). Everything else,
    /// including punctuation, only separates words. The document itself is never changed.
    /// </summary>
    public static IReadOnlyList<string> ExtractWords(string document)
    {
        // NFC writes a letter and its accent as one character when possible, so both ways of typing "é" match.
        // Lowercasing can produce text that is not in NFC, so it is normalized again: "J" + U+030C becomes "ǰ".
        var text = document
            .Normalize(NormalizationForm.FormC)
            .ToLowerInvariant()
            .Normalize(NormalizationForm.FormC);

        var words = new List<string>();
        var word = new StringBuilder();

        // A Rune is a whole character (Unicode scalar value), even when it takes two UTF-16 code units.
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.IsLetter(rune) || Rune.IsDigit(rune) || (word.Length > 0 && IsCombiningMark(rune)))
            {
                word.Append(rune.ToString());
            }
            else if (word.Length > 0)
            {
                words.Add(word.ToString());
                word.Clear();
            }
        }

        if (word.Length > 0) words.Add(word.ToString());
        return words;
    }

    /// <summary>
    /// The terms of a document, including repetitions. Each term has exactly <paramref name="wordsPerTerm"/>
    /// consecutive words, separated by one space, and starts one word after the previous term. With one word
    /// per term, the terms are the words. A document with fewer words than that has no terms.
    /// </summary>
    public static IReadOnlyList<string> BuildTerms(IReadOnlyList<string> words, int wordsPerTerm)
    {
        var terms = new List<string>();

        for (var start = 0; start + wordsPerTerm <= words.Count; start++)
        {
            terms.Add(string.Join(' ', words.Skip(start).Take(wordsPerTerm)));
        }

        return terms;
    }

    /// <summary>
    /// The distinct terms of the whole corpus. The order compares character codes (ordinal), so it does not
    /// depend on the language of the computer or of the page. A term's index is its position in every vector.
    /// </summary>
    public static IReadOnlyList<string> BuildVocabulary(IEnumerable<IReadOnlyList<string>> termsByDocument) =>
        termsByDocument
            .SelectMany(terms => terms)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

    /// <summary>How many times each vocabulary term appears in one document; 0 when it does not appear.</summary>
    public static int[] CountTerms(IReadOnlyList<string> terms, IReadOnlyList<string> vocabulary)
    {
        var occurrences = terms
            .GroupBy(term => term, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        return vocabulary.Select(term => occurrences.GetValueOrDefault(term)).ToArray();
    }

    /// <summary>
    /// Inverse document frequency: larger when fewer documents contain the term. This is the smoothed formula
    /// ln((1 + N) / (1 + DF)) + 1, where N is the number of documents and DF is the number of documents that
    /// contain the term. A term found in every document gets 1. Other tools can use other formulas.
    /// </summary>
    public static double CalculateIdf(int documentCount, int documentFrequency) =>
        Math.Log((1.0 + documentCount) / (1.0 + documentFrequency)) + 1.0;

    /// <summary>TF-IDF weights of one document: each count (TF) multiplied by the IDF of its term.</summary>
    public static double[] CalculateWeights(IReadOnlyList<int> counts, IReadOnlyList<double> idf) =>
        counts.Select((count, position) => count * idf[position]).ToArray();

    /// <summary>
    /// Document frequency (DF) of each term. A document counts once, however many times the term appears in it.
    /// </summary>
    private static int[] CountDocumentsWithTerm(IReadOnlyList<int[]> counts, int vocabularySize) =>
        Enumerable.Range(0, vocabularySize)
            .Select(position => counts.Count(count => count[position] > 0))
            .ToArray();

    private static bool IsCombiningMark(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;
}
