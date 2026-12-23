using AiEngineeringLab.Api.Features.Vectorization.Application;
using AiEngineeringLab.Api.Features.Vectorization.Domain;
using AiEngineeringLab.Api.Features.Vectorization.Endpoints;
using AiEngineeringLab.Api.Http;

namespace AiEngineeringLab.Tests.Features.Vectorization;

public sealed class VectorizationValidatorTests
{
    private static IReadOnlyList<LabError> Validate(
        IReadOnlyList<string?>? documents, string? strategy = VectorizationStrategies.BagOfWords, int? ngramSize = null) =>
        VectorizationValidator.Validate(new VectorizationRequest(documents, strategy, ngramSize));

    private static string[] Codes(IEnumerable<LabError> errors) => errors.Select(error => error.Code).ToArray();

    [Fact]
    public void ValidRequests_HaveNoErrors()
    {
        Assert.Empty(Validate(["a"]));
        Assert.Empty(Validate(["a", "a", "a", "a", "a", "a"], VectorizationStrategies.Tfidf));
        Assert.Empty(Validate(["?!"], VectorizationStrategies.Ngrams, 2));
        Assert.Empty(Validate([new string('a', 60)], VectorizationStrategies.Ngrams, 3));
        Assert.Empty(Validate(["👋🏽 \uFFFF \uFEFFa"]));
    }

    [Fact]
    public void MissingOrEmptyDocuments_ReturnOneError()
    {
        foreach (var documents in new IReadOnlyList<string?>?[] { null, [] })
        {
            var error = Assert.Single(Validate(documents));
            Assert.Equal("DOCUMENTS_REQUIRED", error.Code);
            Assert.Equal("documents", error.Field);
            Assert.Null(error.Parameters);
        }
    }

    [Theory]
    [InlineData(7)]
    [InlineData(200_000)]
    public void TooManyDocuments_SkipsTheDocumentChecksButNotTheOthers(int count)
    {
        var errors = Validate(new string?[count], VectorizationStrategies.Ngrams, 4);

        Assert.Equal(["TOO_MANY_DOCUMENTS", "NGRAM_SIZE_OUT_OF_RANGE"], Codes(errors));
        Assert.Equal("documents", errors[0].Field);
        Assert.Equal(6, errors[0].Parameters!["max"]);
        Assert.Equal(count, errors[0].Parameters!["actual"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\r\n\u00A0")]
    // The page copies .NET's list of white-space characters, which includes U+0085 and U+3000.
    [InlineData("\u0085\u3000\u2028")]
    public void BlankDocument_ReturnsItsIndex(string? blank)
    {
        var error = Assert.Single(Validate(["a", blank]));

        Assert.Equal("DOCUMENT_REQUIRED", error.Code);
        Assert.Equal("documents[1]", error.Field);
        Assert.Equal(1, error.Parameters!["index"]);
    }

    [Fact]
    public void ByteOrderMark_IsNotBlank()
    {
        // U+FEFF is not white space for .NET (JavaScript's trim() removes it), so a long one is too long, not blank.
        var error = Assert.Single(Validate(["a", new string('\uFEFF', 61)]));

        Assert.Equal("DOCUMENT_TOO_LONG", error.Code);
        Assert.Equal(1, error.Parameters!["index"]);
    }

    [Fact]
    public void LongDocument_ReturnsItsIndexAndTheLimit()
    {
        var error = Assert.Single(Validate(["a", "b", new string('c', 61)]));

        Assert.Equal("DOCUMENT_TOO_LONG", error.Code);
        Assert.Equal("documents[2]", error.Field);
        Assert.Equal(2, error.Parameters!["index"]);
        Assert.Equal(60, error.Parameters["max"]);
        Assert.Equal(61, error.Parameters["actual"]);
    }

    [Theory]
    [InlineData(0xD800)] // High half without a low half.
    [InlineData(0xDC00)] // Low half without a high half.
    [InlineData(0xFFFE)] // Valid UTF-16, but string.Normalize can throw for it.
    public void UnsupportedCharacter_ReturnsInvalidUnicode(int codeUnit)
    {
        // Built at run time: attribute arguments are stored as UTF-8, which cannot hold a lone surrogate.
        foreach (var document in new[] { $"{(char)codeUnit}", $"a{(char)codeUnit}b", $"👋{(char)codeUnit}" })
        {
            var error = Assert.Single(Validate([document, "a"]));

            Assert.Equal("INVALID_UNICODE", error.Code);
            Assert.Equal("documents[0]", error.Field);
            Assert.Equal(0, error.Parameters!["index"]);
        }
    }

    [Fact]
    public void EachDocument_HasAtMostOneError_InAFixedOrder()
    {
        // Blank is checked before length, and length before Unicode.
        var errors = Validate([new string(' ', 61), new string('\uFFFE', 61), "\uFFFE", "ok"]);

        Assert.Equal(["DOCUMENT_REQUIRED", "DOCUMENT_TOO_LONG", "INVALID_UNICODE"], Codes(errors));
        Assert.Equal(["documents[0]", "documents[1]", "documents[2]"], errors.Select(error => error.Field));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void MissingStrategy_ReturnsStrategyRequired(string? strategy)
    {
        // The size is not checked when the strategy is not valid.
        var error = Assert.Single(Validate(["a"], strategy, 99));

        Assert.Equal("STRATEGY_REQUIRED", error.Code);
        Assert.Equal("strategy", error.Field);
    }

    [Theory]
    [InlineData("word2vec")]
    [InlineData("TFIDF")]
    [InlineData("bagofwords")]
    public void UnknownStrategy_ReturnsTheSupportedOnes(string strategy)
    {
        var error = Assert.Single(Validate(["a"], strategy, 99));

        Assert.Equal("STRATEGY_UNSUPPORTED", error.Code);
        Assert.Equal("strategy", error.Field);
        Assert.Equal(strategy, error.Parameters!["actual"]);
        Assert.Equal(["bagOfWords", "ngrams", "tfidf"], (IEnumerable<string>)error.Parameters["supported"]);
    }

    [Fact]
    public void Ngrams_WithoutSize_ReturnsNgramSizeRequired()
    {
        var error = Assert.Single(Validate(["a"], VectorizationStrategies.Ngrams));

        Assert.Equal("NGRAM_SIZE_REQUIRED", error.Code);
        Assert.Equal("ngramSize", error.Field);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    [InlineData(4)]
    public void Ngrams_SizeOutOfRange_ReturnsTheLimits(int size)
    {
        var error = Assert.Single(Validate(["a"], VectorizationStrategies.Ngrams, size));

        Assert.Equal("NGRAM_SIZE_OUT_OF_RANGE", error.Code);
        Assert.Equal("ngramSize", error.Field);
        Assert.Equal(2, error.Parameters!["min"]);
        Assert.Equal(3, error.Parameters["max"]);
        Assert.Equal(size, error.Parameters["actual"]);
    }

    [Theory]
    [InlineData(VectorizationStrategies.BagOfWords)]
    [InlineData(VectorizationStrategies.Tfidf)]
    public void OtherStrategies_DoNotCheckTheSize(string strategy)
    {
        Assert.Empty(Validate(["a"], strategy, 99));
    }

    [Fact]
    public void IndependentErrors_AreReturnedTogether_SevenAtMost()
    {
        var withStrategyError = Validate([null, "", " ", null, "", " "], "unknown", 99);
        Assert.Equal([.. Enumerable.Repeat("DOCUMENT_REQUIRED", 6), "STRATEGY_UNSUPPORTED"], Codes(withStrategyError));
        Assert.Equal(Enumerable.Range(0, 6).Select(i => $"documents[{i}]"), withStrategyError.Take(6).Select(e => e.Field));

        var withSizeError = Validate([null, "", " ", null, "", " "], VectorizationStrategies.Ngrams, 99);
        Assert.Equal([.. Enumerable.Repeat("DOCUMENT_REQUIRED", 6), "NGRAM_SIZE_OUT_OF_RANGE"], Codes(withSizeError));

        Assert.Equal(["DOCUMENTS_REQUIRED", "STRATEGY_REQUIRED"], Codes(Validate(null, null)));
    }

    [Fact]
    public void InvalidRequest_HasNoResponse()
    {
        var outcome = VectorizationRunner.Run(new VectorizationRequest(["\uFFFE"], VectorizationStrategies.Tfidf, null));

        Assert.False(outcome.IsValid);
        Assert.Null(outcome.Response);
        Assert.Equal(["INVALID_UNICODE"], Codes(outcome.Errors));
    }
}
