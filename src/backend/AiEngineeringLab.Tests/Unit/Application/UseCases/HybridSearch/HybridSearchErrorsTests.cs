using AiEngineeringLab.Application.Database;
using AiEngineeringLab.Application.UseCases.HybridSearch;

namespace AiEngineeringLab.Tests.Unit.Application.UseCases.HybridSearch;

public sealed class HybridSearchErrorsTests
{
    [Theory]
    [InlineData(DatabaseFailure.Unavailable, "DATABASE_UNAVAILABLE")]
    [InlineData(DatabaseFailure.NotPrepared, "DATABASE_NOT_PREPARED")]
    [InlineData(DatabaseFailure.Timeout, "DATABASE_TIMEOUT")]
    [InlineData(DatabaseFailure.Other, "HYBRID_SEARCH_FAILED")]
    [InlineData(null, "HYBRID_SEARCH_FAILED")] // Not a database problem.
    public void Database_HasACodeForEachReason(DatabaseFailure? failure, string expected)
    {
        var error = HybridSearchErrors.Database(failure);

        Assert.Equal((expected, null, null), (error.Code, error.Field, error.Parameters));
    }

    [Fact]
    public void Corpus_HasAReasonOnlyWhenItIsInvalid()
    {
        var missing = HybridSearchErrors.Corpus(CorpusLoadResult.Missing());
        Assert.Equal("CORPUS_MISSING", missing.Code);
        Assert.Null(missing.Parameters);

        var invalid = HybridSearchErrors.Corpus(CorpusLoadResult.Invalid("checksum"));
        Assert.Equal("CORPUS_INVALID", invalid.Code);
        Assert.Equal("checksum", invalid.Parameters!["reason"]);
    }

    [Fact]
    public void Ollama_NamesTheModelOnlyWhenItIsNotAvailable()
    {
        Assert.Equal("some-model", HybridSearchErrors.Ollama("EMBEDDING_MODEL_NOT_AVAILABLE", "some-model").Parameters!["model"]);

        var timeout = HybridSearchErrors.Ollama("EMBEDDING_TIMEOUT", "some-model");
        Assert.Equal("EMBEDDING_TIMEOUT", timeout.Code);
        Assert.Null(timeout.Parameters);
    }

    [Fact]
    public void ModelChanged_ShowsAtMostTheFirstTwelveCharactersOfEachDigest()
    {
        var error = HybridSearchErrors.ModelChanged("0123456789abcdef", "short");

        Assert.Equal("EMBEDDING_MODEL_CHANGED", error.Code);
        Assert.Equal("0123456789ab", error.Parameters!["storedDigest"]);
        Assert.Equal("short", error.Parameters["currentDigest"]);
    }
}
