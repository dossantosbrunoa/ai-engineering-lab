using AiEngineeringLab.Domain.Vectorization;

namespace AiEngineeringLab.Tests.Unit.Domain.Vectorization;

public sealed class TextVectorizerTests
{
    [Theory]
    [InlineData("GATO, gato!", "gato|gato")]
    [InlineData("a", "a")]
    [InlineData("7 x 42", "7|x|42")]
    [InlineData("The cat sat.", "the|cat|sat")]
    [InlineData("Água, ÁGUA e agua", "água|água|e|agua")]
    [InlineData("E104: tela-preta 3,5", "e104|tela|preta|3|5")]
    [InlineData("!!!", "")]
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
    [InlineData(1, "the|cat|sat|the")]
    [InlineData(2, "the cat|cat sat|sat the")]
    [InlineData(4, "the cat sat the")]
    [InlineData(5, "")] // Fewer words than one term needs.
    public void BuildTerms_JoinsConsecutiveWordsAndKeepsRepetitions(int wordsPerTerm, string expected) =>
        Assert.Equal(
            expected.Split('|', StringSplitOptions.RemoveEmptyEntries),
            TextVectorizer.BuildTerms(["the", "cat", "sat", "the"], wordsPerTerm));

    [Fact]
    public void BuildVocabulary_HasEachTermOnceInOrdinalOrder() =>
        // Ordinal order compares character codes: digits, then "a" to "z", then "é".
        Assert.Equal(["10", "9", "cat", "zoo", "é"], TextVectorizer.BuildVocabulary([["zoo", "é", "cat"], ["cat", "9", "10"], []]));

    [Fact]
    public void CountTerms_FollowsTheVocabulary() =>
        Assert.Equal([2, 0, 1], TextVectorizer.CountTerms(["cat", "the", "cat"], ["cat", "dog", "the"]));

    [Fact]
    public void CountDocumentsWithTerm_CountsEachDocumentOnce() =>
        Assert.Equal([2, 1, 0], TextVectorizer.CountDocumentsWithTerm([[3, 0, 0], [1, 1, 0]], 3));

    [Fact]
    public void CalculateIdf_IsLargerForRarerTerms_AndOneForATermInEveryDocument()
    {
        Assert.Equal(1.0, TextVectorizer.CalculateIdf(3, 3));
        Assert.Equal(1.6931471805599453, TextVectorizer.CalculateIdf(3, 1), precision: 12); // ln(4 / 2) + 1
    }

    [Fact]
    public void CalculateWeights_MultipliesEachCountByItsIdf() =>
        Assert.Equal([3.0, 0.0, 2.0], TextVectorizer.CalculateWeights([2, 0, 2], [1.5, 1.7, 1.0]));
}
