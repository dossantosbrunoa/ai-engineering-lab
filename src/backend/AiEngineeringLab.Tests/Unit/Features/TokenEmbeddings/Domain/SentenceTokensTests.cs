using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;

namespace AiEngineeringLab.Tests.Unit.Features.TokenEmbeddings.Domain;

public sealed class SentenceTokensTests
{
    private static SentenceTokens Sentence(params int[] ids) =>
        new("text", [.. ids.Select((id, position) => new TokenItem(position, id, null))]);

    [Fact]
    public void ReferencePosition_IsTheNearestEarlierDifferentToken_NeverPositionZero()
    {
        Assert.Equal(2, Sentence(10, 11, 12, 13).ReferenceFor(3)!.Position);
        // Repeated IDs are skipped.
        Assert.Equal(1, Sentence(10, 11, 13, 13).ReferenceFor(3)!.Position);
        // Position 0 is never the reference: the nearest later different token is used instead.
        Assert.Equal(2, Sentence(10, 13, 14).ReferenceFor(1)!.Position);
        // No other token except position 0: no reference.
        Assert.Null(Sentence(10, 13).ReferenceFor(1));
        Assert.Null(Sentence(10, 13, 13).ReferenceFor(1));
    }
}
