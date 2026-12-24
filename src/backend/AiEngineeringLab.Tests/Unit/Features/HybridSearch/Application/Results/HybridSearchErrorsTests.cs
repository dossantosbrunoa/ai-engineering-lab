using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Results;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Application.Results;

public sealed class HybridSearchErrorsTests
{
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
