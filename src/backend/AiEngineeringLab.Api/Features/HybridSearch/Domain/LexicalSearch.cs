using System.Globalization;
using System.Text;

namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>A passage with a BM25 score above 0, and the search words it contains (in the search text's order).</summary>
public sealed record ScoredPassage(CorpusPassage Passage, double Score, IReadOnlyList<string> MatchedWords);

/// <summary>The outcome of one lexical search; <c>Ranked</c> holds every passage with a score above 0, best first.</summary>
public sealed record LexicalScoring(IReadOnlyList<string> SearchWords, IReadOnlyList<string> NotInCollection, IReadOnlyList<ScoredPassage> Ranked);

/// <summary>
/// The lexical search of this lab: a simplified educational BM25, computed on every search over all stored passages,
/// with no word index and no cache (LAB-005 specification, "Lexical search"). It follows the form of Apache Lucene's
/// BM25Similarity, which omits the constant factor (k1 + 1) of the textbook formula: with a fixed k1 the order is the
/// same, but the values are smaller. Search engines prepare a word index in advance instead.
/// </summary>
public static class LexicalSearch
{
    /// <summary>BM25 settings: Apache Lucene's defaults, fixed in this lab.</summary>
    public const double K1 = 1.2;

    public const double B = 0.75;

    /// <summary>
    /// The words of a text, in order and in lowercase: LAB-002's extraction policy, re-implemented in this slice
    /// (features do not import each other). A word starts with a letter or a decimal digit and continues with letters,
    /// decimal digits or combining marks (such as a separate accent). Everything else, including punctuation, only
    /// separates words. No stemming, no common-word list, no accent folding. The text itself is never changed.
    /// </summary>
    public static IReadOnlyList<string> ExtractWords(string text)
    {
        // NFC writes a letter and its accent as one character when possible, so both ways of typing "é" match.
        // Lowercasing can produce text that is not in NFC, so it is normalized again.
        var normalized = text
            .Normalize(NormalizationForm.FormC)
            .ToLowerInvariant()
            .Normalize(NormalizationForm.FormC);

        var words = new List<string>();
        var word = new StringBuilder();

        // A Rune is a whole character (Unicode scalar value), even when it takes two UTF-16 code units.
        foreach (var rune in normalized.EnumerateRunes())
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

    /// <summary>BM25's inverse document frequency: ln(1 + (N − DF + 0.5) / (DF + 0.5)). Always above 0.</summary>
    public static double Idf(int passages, int documentFrequency) =>
        Math.Log(1 + (passages - documentFrequency + 0.5) / (documentFrequency + 0.5));

    /// <summary>
    /// The score of one word in one passage: IDF × TF / (TF + k1 × (1 − b + b × length / average length)). With TF = 0
    /// it is 0. It approaches IDF as TF grows, and never reaches it.
    /// </summary>
    public static double WordScore(double idf, int termFrequency, int length, double averageLength, double k1, double b) =>
        termFrequency == 0 ? 0 : idf * termFrequency / (termFrequency + k1 * (1 - b + b * length / averageLength));

    /// <summary>
    /// Scores every passage for the search text. A passage's score is the sum, over the distinct search words it
    /// contains, of their word scores, added in the order of the words' first occurrence in the search text; a search
    /// word repeated in the search text counts once. Only passages with a score above 0 are listed, sorted by score
    /// (highest first) and then by source ID (ordinal), so ties always come out in the same order.
    /// </summary>
    public static LexicalScoring Score(string searchText, IReadOnlyList<CorpusPassage> passages, double k1, double b)
    {
        // Distinct words in the order of their first occurrence (Enumerable.Distinct does not promise an order).
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var searchWords = new List<string>();
        foreach (var word in ExtractWords(searchText))
        {
            if (seen.Add(word)) searchWords.Add(word);
        }

        if (passages.Count == 0) return new(searchWords, searchWords, []);

        // Statistics of the collection: words per passage, term frequencies and document frequencies.
        var counts = new List<Dictionary<string, int>>(passages.Count);
        var lengths = new int[passages.Count];
        var totalWords = 0L;
        for (var i = 0; i < passages.Count; i++)
        {
            var words = ExtractWords(passages[i].Content);
            lengths[i] = words.Count;
            totalWords += words.Count;
            var termFrequencies = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var word in words) termFrequencies[word] = termFrequencies.GetValueOrDefault(word) + 1;
            counts.Add(termFrequencies);
        }

        var averageLength = (double)totalWords / passages.Count;
        var documentFrequencies = searchWords.ToDictionary(word => word, word => counts.Count(count => count.ContainsKey(word)), StringComparer.Ordinal);
        var notInCollection = searchWords.Where(word => documentFrequencies[word] == 0).ToList();
        var idf = searchWords.ToDictionary(word => word, word => Idf(passages.Count, documentFrequencies[word]), StringComparer.Ordinal);

        var ranked = new List<ScoredPassage>();
        for (var i = 0; i < passages.Count; i++)
        {
            var score = 0.0;
            var matched = new List<string>();
            foreach (var word in searchWords)
            {
                var termFrequency = counts[i].GetValueOrDefault(word);
                if (termFrequency == 0) continue;
                score += WordScore(idf[word], termFrequency, lengths[i], averageLength, k1, b);
                matched.Add(word);
            }

            if (score > 0) ranked.Add(new ScoredPassage(passages[i], score, matched));
        }

        ranked.Sort((x, y) =>
        {
            var byScore = y.Score.CompareTo(x.Score);
            return byScore != 0 ? byScore : string.CompareOrdinal(x.Passage.SourceId, y.Passage.SourceId);
        });
        return new(searchWords, notInCollection, ranked);
    }

    private static bool IsCombiningMark(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark
            or UnicodeCategory.EnclosingMark;
}
