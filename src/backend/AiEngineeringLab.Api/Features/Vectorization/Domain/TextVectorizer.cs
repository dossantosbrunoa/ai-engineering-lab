using System.Globalization;
using System.Text;

namespace AiEngineeringLab.Api.Features.Vectorization.Domain;

/// <summary>
/// Turns documents into vectors. The steps are the same for every strategy:
/// documents → words → terms → vocabulary → counts. TF-IDF then turns the counts into weights.
/// These are simplified educational implementations; other tools use other rules and formulas.
/// </summary>
public static class TextVectorizer
{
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
    public static int[] CountDocumentsWithTerm(IReadOnlyList<int[]> counts, int vocabularySize) =>
        Enumerable.Range(0, vocabularySize)
            .Select(position => counts.Count(count => count[position] > 0))
            .ToArray();

    private static bool IsCombiningMark(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;
}
