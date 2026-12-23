using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using AiEngineeringLab.Api.Features.Vectorization.Application;
using AiEngineeringLab.Api.Features.Vectorization.Domain;
using AiEngineeringLab.Api.Features.Vectorization.Endpoints;

namespace AiEngineeringLab.Tests.Features.Vectorization;

/// <summary>
/// Checks extraction, counts and TF-IDF weights. The expected sample results come from
/// docs/labs/LAB-002-text-vectorization.md ("Expected sample results"); the weights are written
/// here as constants (natural logarithms calculated separately), not with the code under test.
/// </summary>
public sealed class VectorizationRunnerTests
{
    private const double Tolerance = 1e-10;

    private const double OnePlusLn2 = 1.6931471805599453; // 1 + ln(4/2)
    private const double OnePlusLn4Over3 = 1.2876820724517809; // 1 + ln(4/3)
    private const double OnePlusLn5Over3 = 1.5108256237659907; // 1 + ln(5/3)
    private const double OnePlusLn5Over4 = 1.2231435513142097; // 1 + ln(5/4)

    private static VectorizationResponse RunOk(string strategy, int? ngramSize, params string[] documents)
    {
        var outcome = VectorizationRunner.Run(new VectorizationRequest(documents, strategy, ngramSize));
        Assert.True(outcome.IsValid, string.Join(", ", outcome.Errors.Select(e => e.Code)));
        return outcome.Response!;
    }

    private static VectorizationResponse BagOfWords(params string[] documents) =>
        RunOk(VectorizationStrategies.BagOfWords, null, documents);

    private static VectorizationResponse Ngrams(int size, params string[] documents) =>
        RunOk(VectorizationStrategies.Ngrams, size, documents);

    private static VectorizationResponse Tfidf(params string[] documents) =>
        RunOk(VectorizationStrategies.Tfidf, null, documents);

    private static byte[] SampleBytes(string fileName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "datasets", "vectorization")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return File.ReadAllBytes(Path.Combine(directory.FullName, "datasets", "vectorization", fileName));
    }

    private static string[] Sample(string fileName) => JsonSerializer.Deserialize<string[]>(SampleBytes(fileName))!;

    /// <summary>Each vocabulary term followed by its value in every document, for example "gato: 1 1 1".</summary>
    private static string[] Rows(VectorizationResponse response) =>
        response.Vocabulary
            .Select((term, position) =>
                $"{term}: {string.Join(' ', response.Vectors.Select(v => v[position].ToString(CultureInfo.InvariantCulture)))}")
            .ToArray();

    private static void AssertClose(IEnumerable<double> expected, IEnumerable<double> actual)
    {
        var expectedValues = expected.ToArray();
        var actualValues = actual.ToArray();
        Assert.Equal(expectedValues.Length, actualValues.Length);
        for (var i = 0; i < expectedValues.Length; i++)
        {
            Assert.InRange(actualValues[i], expectedValues[i] - Tolerance, expectedValues[i] + Tolerance);
        }
    }

    // ---- Word extraction ----

    [Theory]
    [InlineData("GATO, gato!", "gato|gato")]
    [InlineData("a", "a")]
    [InlineData("7 x 42", "7|x|42")]
    [InlineData("e-mail", "e|mail")]
    [InlineData("don't", "don|t")]
    [InlineData("3.14", "3|14")]
    [InlineData("C# snake_case", "c|snake|case")]
    [InlineData("one\ntwo\r\nthree\tfour", "one|two|three|four")]
    [InlineData("the cats and the cat", "the|cats|and|the|cat")] // No stop-word removal and no stemming.
    [InlineData("?! … 👋🏽", "")]
    [InlineData("x² ½ Ⅷ", "x")] // Other kinds of numbers are not decimal digits.
    [InlineData("猫が犬を追いかける", "猫が犬を追いかける")] // Limitation: no spaces between words.
    public void ExtractWords_UsesLettersDigitsAndLowercase(string document, string expected)
    {
        Assert.Equal(expected.Split('|', StringSplitOptions.RemoveEmptyEntries), TextVectorizer.ExtractWords(document));
    }

    [Fact]
    public void ExtractWords_KeepsAccentsAndMatchesBothWaysOfTypingThem()
    {
        // "café" with one character for "é", "café" with "e" + a separate accent, and "cafe".
        Assert.Equal(["caf\u00E9", "caf\u00E9", "cafe"], TextVectorizer.ExtractWords("caf\u00E9 cafe\u0301 cafe"));
    }

    [Fact]
    public void ExtractWords_NormalizesAgainAfterLowercasing()
    {
        // "J" + U+030C has no single-character uppercase form, but its lowercase form is U+01F0.
        Assert.Equal(["\u01F0"], TextVectorizer.ExtractWords("J\u030C"));
        Assert.Equal(["\u01F0"], TextVectorizer.ExtractWords("\u01F0"));
    }

    [Fact]
    public void ExtractWords_CombiningMark_ContinuesAWordButDoesNotStartOne()
    {
        // "x" + U+0302 has no single-character form, so the mark stays as a separate character.
        Assert.Equal(["x\u0302y"], TextVectorizer.ExtractWords("x\u0302y"));
        Assert.Equal(["abc"], TextVectorizer.ExtractWords("\u0302abc"));
        Assert.Equal(["a", "b"], TextVectorizer.ExtractWords("a \u0302b"));
        Assert.Equal(["1\u0302"], TextVectorizer.ExtractWords("1\u0302"));
    }

    [Fact]
    public void ExtractWords_SupplementaryLetters_AreNotSplit()
    {
        // U+10400 (Deseret capital letter) takes two UTF-16 code units; its lowercase form is U+10428.
        Assert.Equal(["\U00010428\U00010428"], TextVectorizer.ExtractWords("\U00010400\U00010428"));
    }

    [Theory]
    [InlineData("tr-TR")]
    [InlineData("pt-BR")]
    [InlineData("en-US")]
    public void Run_DoesNotDependOnTheCultureOfTheComputer(string cultureName)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultureName);

            // Turkish lowercases "I" to "ı", and cultural sorting puts "água" before "zebra".
            var response = Tfidf("TITLE água", "zebra title");

            Assert.Equal(["title", "zebra", "água"], response.Vocabulary);
            AssertClose([1, 0, 1.4054651081081644], response.Vectors[0]); // 1 + ln(3/2)
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Run_DoesNotChangeTheSubmittedDocuments()
    {
        string[] documents = ["Cafe\u0301, GATO!", "B"];
        string[] copy = [.. documents];

        BagOfWords(documents);

        Assert.Equal(copy, documents);
    }

    // ---- Samples ----

    [Theory]
    [InlineData("portuguese.json", 85, "c0758f837bdefcb9c2993a09c0cb12919ffe55fe9d1aa84136299ea23e089855")]
    [InlineData("english.json", 79, "3793f17fe065f9808d034c64d6d4d8716cbea8044980744850930fcbfe164cd4")]
    public void SampleFiles_HaveTheExactBytesOfTheSpecification(string fileName, int size, string sha256)
    {
        var bytes = SampleBytes(fileName);

        Assert.Equal(size, bytes.Length);
        Assert.Equal(sha256, Convert.ToHexStringLower(SHA256.HashData(bytes)));
        Assert.DoesNotContain((byte)'\r', bytes);
    }

    [Fact]
    public void SampleFiles_HaveTheDocumentsOfTheSpecification()
    {
        Assert.Equal(["o gato persegue o cachorro", "o cachorro persegue o gato", "o gato dorme"], Sample("portuguese.json"));
        Assert.Equal(["the cat chases the dog", "the dog chases the cat", "the cat sleeps"], Sample("english.json"));
    }

    [Fact]
    public void PortugueseSample_CountsWordsAndSequences()
    {
        var sample = Sample("portuguese.json");

        var words = BagOfWords(sample);
        Assert.Equal(["cachorro: 1 1 0", "dorme: 0 0 1", "gato: 1 1 1", "o: 2 2 1", "persegue: 1 1 0"], Rows(words));
        Assert.Equal(new VectorizationMetrics(3, 5, 13), words.Metrics);

        var pairs = Ngrams(2, sample);
        Assert.Equal(
            ["cachorro persegue: 0 1 0", "gato dorme: 0 0 1", "gato persegue: 1 0 0", "o cachorro: 1 1 0", "o gato: 1 1 1", "persegue o: 1 1 0"],
            Rows(pairs));
        Assert.Equal(new VectorizationMetrics(3, 6, 10), pairs.Metrics);

        var triples = Ngrams(3, sample);
        Assert.Equal(
            ["cachorro persegue o: 0 1 0", "gato persegue o: 1 0 0", "o cachorro persegue: 0 1 0", "o gato dorme: 0 0 1",
                "o gato persegue: 1 0 0", "persegue o cachorro: 1 0 0", "persegue o gato: 0 1 0"],
            Rows(triples));
        Assert.Equal(new VectorizationMetrics(3, 7, 7), triples.Metrics);
    }

    [Fact]
    public void EnglishSample_CountsWordsAndSequences()
    {
        var sample = Sample("english.json");

        var words = BagOfWords(sample);
        Assert.Equal(["cat: 1 1 1", "chases: 1 1 0", "dog: 1 1 0", "sleeps: 0 0 1", "the: 2 2 1"], Rows(words));
        Assert.Equal(new VectorizationMetrics(3, 5, 13), words.Metrics);

        var pairs = Ngrams(2, sample);
        Assert.Equal(
            ["cat chases: 1 0 0", "cat sleeps: 0 0 1", "chases the: 1 1 0", "dog chases: 0 1 0", "the cat: 1 1 1", "the dog: 1 1 0"],
            Rows(pairs));
        Assert.Equal(new VectorizationMetrics(3, 6, 10), pairs.Metrics);

        var triples = Ngrams(3, sample);
        Assert.Equal(
            ["cat chases the: 1 0 0", "chases the cat: 0 1 0", "chases the dog: 1 0 0", "dog chases the: 0 1 0",
                "the cat chases: 1 0 0", "the cat sleeps: 0 0 1", "the dog chases: 0 1 0"],
            Rows(triples));
        Assert.Equal(new VectorizationMetrics(3, 7, 7), triples.Metrics);
    }

    [Theory]
    [InlineData("portuguese.json")]
    [InlineData("english.json")]
    public void Samples_OnlySequencesTellTheFirstTwoDocumentsApart(string fileName)
    {
        var sample = Sample(fileName);

        var words = BagOfWords(sample);
        Assert.Equal(words.Vectors[0], words.Vectors[1]);

        var weights = Tfidf(sample);
        Assert.Equal(weights.Vectors[0], weights.Vectors[1]);

        var pairs = Ngrams(2, sample);
        Assert.Equal(2, pairs.Vocabulary.Where((_, i) => pairs.Vectors[0][i] != pairs.Vectors[1][i]).Count());
    }

    [Fact]
    public void PortugueseSample_TfidfWeightsMatchTheCalculatedValues()
    {
        var response = Tfidf(Sample("portuguese.json"));

        Assert.Equal(["cachorro", "dorme", "gato", "o", "persegue"], response.Vocabulary);
        Assert.Equal([2, 1, 3, 3, 2], response.DocumentFrequencies!);
        AssertClose([OnePlusLn4Over3, OnePlusLn2, 1, 1, OnePlusLn4Over3], response.InverseDocumentFrequencies!);
        AssertClose([OnePlusLn4Over3, 0, 1, 2, OnePlusLn4Over3], response.Vectors[0]);
        AssertClose([OnePlusLn4Over3, 0, 1, 2, OnePlusLn4Over3], response.Vectors[1]);
        AssertClose([0, OnePlusLn2, 1, 1, 0], response.Vectors[2]);
        Assert.Equal(new VectorizationMetrics(3, 5, 13), response.Metrics);
    }

    [Fact]
    public void EnglishSample_TfidfWeightsMatchTheCalculatedValues()
    {
        var response = Tfidf(Sample("english.json"));

        Assert.Equal(["cat", "chases", "dog", "sleeps", "the"], response.Vocabulary);
        Assert.Equal([3, 2, 2, 1, 3], response.DocumentFrequencies!);
        AssertClose([1, OnePlusLn4Over3, OnePlusLn4Over3, 0, 2], response.Vectors[0]);
        AssertClose([1, 0, 0, OnePlusLn2, 1], response.Vectors[2]);
    }

    [Theory]
    [InlineData("portuguese.json", "dorme")]
    [InlineData("english.json", "sleeps")]
    public void Samples_AddingAnExistingWord_ChangesWeightsButNotCounts(string fileName, string word)
    {
        var sample = Sample(fileName);
        var before = Tfidf(sample);
        var after = Tfidf([.. sample, word]);

        // The vocabulary and the counts of the first three documents stay the same.
        Assert.Equal(before.Vocabulary, after.Vocabulary);
        Assert.Equal(before.TermCounts!, after.TermCounts!.Take(3));
        Assert.Equal(new VectorizationMetrics(4, 5, 14), after.Metrics);
        Assert.Equal(Rows(BagOfWords(sample)).Select(row => row + (row.StartsWith(word + ":", StringComparison.Ordinal) ? " 1" : " 0")),
            Rows(BagOfWords([.. sample, word])));

        // The word in two documents instead of one weighs less; the words of the other documents weigh more.
        for (var position = 0; position < after.Vocabulary.Count; position++)
        {
            var isAddedWord = after.Vocabulary[position] == word;
            var expectedIdf = after.DocumentFrequencies![position] == 3 ? OnePlusLn5Over4 : OnePlusLn5Over3;
            AssertClose([expectedIdf], [after.InverseDocumentFrequencies![position]]);
            Assert.Equal(isAddedWord, after.InverseDocumentFrequencies[position] < before.InverseDocumentFrequencies![position]);
            Assert.Equal(after.TermCounts![2][position] * after.InverseDocumentFrequencies[position], after.Vectors[2][position], Tolerance);
        }
    }

    // ---- Terms, vocabulary and counts ----

    [Fact]
    public void Ngrams_UseExactlyTheChosenSizeAndCountRepetitions()
    {
        var response = Ngrams(2, "a b a b");

        Assert.Equal(["a b: 2", "b a: 1"], Rows(response));
        Assert.Equal(new VectorizationMetrics(1, 2, 3), response.Metrics);
        Assert.Equal(["a b a", "b a b"], Ngrams(3, "a b a b").Vocabulary);
    }

    [Fact]
    public void Ngrams_NeverCrossDocuments_ButCrossPunctuation()
    {
        Assert.Equal(["a b", "c d"], Ngrams(2, "a b", "c d").Vocabulary);
        Assert.Equal(["a b", "b c"], Ngrams(2, "a. B, c").Vocabulary);
    }

    [Fact]
    public void Ngrams_ShortDocument_GetsOnlyZeros()
    {
        var response = Ngrams(3, "one two", "one two three", "?!");

        Assert.Equal(["one two three: 0 1 0"], Rows(response));
        Assert.Equal(new VectorizationMetrics(3, 1, 1), response.Metrics);
    }

    [Fact]
    public void Vectors_FollowTheDocumentOrder_AndDuplicatesAreKept()
    {
        Assert.Equal(["a: 1 0 1", "b: 0 2 0"], Rows(BagOfWords("a", "b b", "a")));
        Assert.Equal(["a: 0 1 1", "b: 2 0 0"], Rows(BagOfWords("b b", "a", "a")));
    }

    [Theory]
    [InlineData(VectorizationStrategies.BagOfWords, null, "?!")]
    [InlineData(VectorizationStrategies.Tfidf, null, "?!")]
    [InlineData(VectorizationStrategies.Ngrams, 2, "one")]
    [InlineData(VectorizationStrategies.Ngrams, 3, "one two")]
    public void EmptyVocabulary_IsASuccessfulResult(string strategy, int? size, string document)
    {
        var response = RunOk(strategy, size, document, "…");

        Assert.Empty(response.Vocabulary);
        Assert.Equal(2, response.Vectors.Count);
        Assert.All(response.Vectors, Assert.Empty);
        Assert.Equal(new VectorizationMetrics(2, 0, 0), response.Metrics);

        if (strategy == VectorizationStrategies.Tfidf)
        {
            Assert.Equal(2, response.TermCounts!.Count);
            Assert.All(response.TermCounts, Assert.Empty);
            Assert.Empty(response.DocumentFrequencies!);
            Assert.Empty(response.InverseDocumentFrequencies!);
        }
    }

    [Fact]
    public void LargestVocabulary_HasOnePositionForEveryTerm()
    {
        // Six documents with 30 different one-character words each: 180 terms.
        var documents = Enumerable.Range(0, 6)
            .Select(d => string.Join(' ', Enumerable.Range(0, 30).Select(i => (char)(0x4E00 + (d * 30) + i))))
            .ToArray();
        Assert.All(documents, document => Assert.Equal(59, document.Length));

        var response = Tfidf(documents);

        Assert.Equal(new VectorizationMetrics(6, 180, 180), response.Metrics);
        Assert.Equal(response.Vocabulary.Order(StringComparer.Ordinal), response.Vocabulary);
        Assert.All(response.Vectors, vector =>
        {
            Assert.Equal(180, vector.Count);
            Assert.Equal(30, vector.Count(value => value > 0));
        });
    }

    // ---- TF-IDF ----

    [Fact]
    public void Tfidf_RepetitionChangesTheCountButNotTheDocumentFrequency()
    {
        var response = Tfidf("a a a", "b");

        Assert.Equal(["a", "b"], response.Vocabulary);
        Assert.Equal([1, 1], response.DocumentFrequencies!);
        Assert.Equal([3, 0], response.TermCounts![0]);
        AssertClose([3 * 1.4054651081081644, 0], response.Vectors[0]); // 3 × (1 + ln(3/2))
    }

    [Fact]
    public void Tfidf_DuplicatesAndDocumentsWithoutTermsCountAsDocuments()
    {
        // N = 4 and DF("a") = 2, so IDF = 1 + ln(5/3).
        var response = Tfidf("a", "a", "?!", "b");

        Assert.Equal([2, 1], response.DocumentFrequencies!);
        AssertClose([OnePlusLn5Over3], [response.InverseDocumentFrequencies![0]]);
        Assert.Equal([0.0, 0.0], response.Vectors[2]);
    }

    [Fact]
    public void Tfidf_OneDocument_HasItsCountsAsWeights()
    {
        var response = Tfidf("b a b");

        Assert.Equal([1.0, 1.0], response.InverseDocumentFrequencies!);
        Assert.Equal([1.0, 2.0], response.Vectors[0]);
    }

    [Fact]
    public void Tfidf_ArraysAreAlignedAndFinite()
    {
        var response = Tfidf("one two two", "two three", "four");

        Assert.Equal(response.Vocabulary.Count, response.DocumentFrequencies!.Count);
        Assert.Equal(response.Vocabulary.Count, response.InverseDocumentFrequencies!.Count);
        Assert.Equal(response.Metrics.TermCount, response.TermCounts!.Sum(counts => counts.Sum()));

        for (var document = 0; document < response.Vectors.Count; document++)
        {
            for (var position = 0; position < response.Vocabulary.Count; position++)
            {
                var weight = response.Vectors[document][position];
                var count = response.TermCounts![document][position];
                Assert.True(double.IsFinite(weight));
                Assert.Equal(count * response.InverseDocumentFrequencies[position], weight, Tolerance);
                Assert.Equal(count == 0, weight == 0);
            }
        }
    }

    [Theory]
    [InlineData(VectorizationStrategies.BagOfWords, null)]
    [InlineData(VectorizationStrategies.Ngrams, 2)]
    public void CountStrategies_HaveNoTfidfValues(string strategy, int? size)
    {
        var response = RunOk(strategy, size, "a b", "b a");

        Assert.Null(response.TermCounts);
        Assert.Null(response.DocumentFrequencies);
        Assert.Null(response.InverseDocumentFrequencies);
        Assert.Equal(strategy, response.Strategy);
        Assert.Equal(size, response.NgramSize);
    }

    [Theory]
    [InlineData(VectorizationStrategies.BagOfWords)]
    [InlineData(VectorizationStrategies.Tfidf)]
    public void OtherStrategies_IgnoreTheSize(string strategy)
    {
        var response = RunOk(strategy, 99, "a b");

        Assert.Null(response.NgramSize);
        Assert.Equal(["a", "b"], response.Vocabulary);
    }

    [Fact]
    public void Run_SameRequest_ReturnsTheSameResult()
    {
        var first = JsonSerializer.Serialize(Tfidf(Sample("english.json")));

        Assert.All(Enumerable.Range(0, 5), _ => Assert.Equal(first, JsonSerializer.Serialize(Tfidf(Sample("english.json")))));
    }
}
