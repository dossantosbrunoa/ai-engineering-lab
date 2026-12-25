using AiEngineeringLab.Api.Features.Chunking.Application;
using AiEngineeringLab.Api.Features.Chunking.Domain;
using AiEngineeringLab.Api.Features.Chunking.Endpoints;
using AiEngineeringLab.Application.Errors;

namespace AiEngineeringLab.Tests.Unit.Features.Chunking.Application;

public sealed class ChunkingValidatorTests
{
    private static ChunkingRequest Fixed(string text, int? size = 80, int? overlap = 0) =>
        new(text, ChunkingStrategies.Fixed, size, overlap);

    private static LabError SingleError(ChunkingRequest request) => Assert.Single(ChunkingValidator.Validate(request));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n\t ")]
    public void MissingOrWhitespaceText_IsRejected(string? text)
    {
        var error = SingleError(Fixed(text!));

        Assert.Equal(ChunkingErrorCodes.TextRequired, error.Code);
        Assert.Equal("text", error.Field);
    }

    [Fact]
    public void TextAtMaximumLength_IsAccepted() =>
        Assert.Empty(ChunkingValidator.Validate(Fixed(new string('a', ChunkingValidator.MaxTextLength), size: 5000)));

    [Fact]
    public void TextOverMaximumLength_IsRejectedWithParameters()
    {
        var error = SingleError(Fixed(new string('a', ChunkingValidator.MaxTextLength + 1), size: 5000));

        Assert.Equal(ChunkingErrorCodes.TextTooLong, error.Code);
        Assert.Equal(ChunkingValidator.MaxTextLength, error.Parameters!["max"]);
        Assert.Equal(ChunkingValidator.MaxTextLength + 1, error.Parameters!["actual"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingStrategy_IsRejected(string? strategy)
    {
        var error = SingleError(new ChunkingRequest("text", strategy, 80, 0));

        Assert.Equal(ChunkingErrorCodes.StrategyRequired, error.Code);
    }

    [Theory]
    [InlineData("semantic")]
    [InlineData("Fixed")] // identifiers are case-sensitive
    public void UnsupportedStrategy_IsRejectedWithSupportedList(string strategy)
    {
        var error = SingleError(new ChunkingRequest("text", strategy, 80, 0));

        Assert.Equal(ChunkingErrorCodes.StrategyUnsupported, error.Code);
        Assert.Equal(strategy, error.Parameters!["actual"]);
        Assert.Equal(ChunkingStrategies.All, error.Parameters!["supported"]);
    }

    [Fact]
    public void FixedWithoutChunkSize_IsRejected() =>
        Assert.Equal(ChunkingErrorCodes.ChunkSizeRequired, SingleError(Fixed("text", size: null)).Code);

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    [InlineData(5000, true)]
    [InlineData(5001, false)]
    [InlineData(-1, false)]
    public void ChunkSizeBoundaries(int size, bool valid)
    {
        var errors = ChunkingValidator.Validate(Fixed("some text", size));

        Assert.Equal(valid, errors.Count == 0);
        if (!valid)
        {
            var error = Assert.Single(errors);
            Assert.Equal(ChunkingErrorCodes.ChunkSizeOutOfRange, error.Code);
            Assert.Equal(10, error.Parameters!["min"]);
            Assert.Equal(5000, error.Parameters!["max"]);
            Assert.Equal(size, error.Parameters!["actual"]);
        }
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(79, true)]
    [InlineData(80, false)]
    public void OverlapBoundaries(int overlap, bool valid)
    {
        var errors = ChunkingValidator.Validate(Fixed("some text", 80, overlap));

        Assert.Equal(valid, errors.Count == 0);
        if (!valid)
        {
            var error = Assert.Single(errors);
            Assert.Equal(ChunkingErrorCodes.OverlapOutOfRange, error.Code);
            Assert.Equal(0, error.Parameters!["min"]);
            Assert.Equal(79, error.Parameters!["max"]);
            Assert.Equal(overlap, error.Parameters!["actual"]);
        }
    }

    [Fact]
    public void OverlapIsNotCheckedWhenChunkSizeIsInvalid() =>
        Assert.Equal(ChunkingErrorCodes.ChunkSizeOutOfRange, SingleError(Fixed("text", 5, 99)).Code);

    [Fact]
    public void IndependentErrors_AreReturnedTogether()
    {
        var errors = ChunkingValidator.Validate(new ChunkingRequest("", null, null, null));

        Assert.Equal(
            [ChunkingErrorCodes.TextRequired, ChunkingErrorCodes.StrategyRequired],
            errors.Select(error => error.Code));

        var fixedErrors = ChunkingValidator.Validate(Fixed(" ", size: 3));
        Assert.Equal(
            [ChunkingErrorCodes.TextRequired, ChunkingErrorCodes.ChunkSizeOutOfRange],
            fixedErrors.Select(error => error.Code));
    }

    [Fact]
    public void FixedRunThatWouldProduceTooManyChunks_IsRejectedBeforeProcessing()
    {
        var error = SingleError(Fixed(new string('a', 20_000), size: 10, overlap: 9));

        Assert.Equal(ChunkingErrorCodes.TooManyChunks, error.Code);
        Assert.Equal(ChunkingValidator.MaxChunks, error.Parameters!["max"]);
        Assert.Equal(19_991, error.Parameters!["estimated"]); // ceil((20000 - 9) / 1)
    }
}
