namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>A passage of the combined list: its RRF score and its position in each list (null when it is not in it).</summary>
public sealed record FusedPassage(string SourceId, double Score, int? LexicalRank, int? VectorRank)
{
    public int BestRank => Math.Min(LexicalRank ?? int.MaxValue, VectorRank ?? int.MaxValue);
}

/// <summary>
/// Reciprocal Rank Fusion (Cormack, Clarke and Büttcher, 2009): combines ranked lists using only each passage's
/// position, so the lists' scores need not be comparable. Each list contributes its first passages (20 in this lab).
/// </summary>
public static class ReciprocalRankFusion
{
    /// <summary>The RRF constant; 60 is the value of Cormack, Clarke and Büttcher (2009) and of Azure AI Search.</summary>
    public const int RrfConstant = 60;

    /// <summary>Each method's first passages that take part in the fusion.</summary>
    public const int Candidates = 20;

    /// <summary>The value one list gives a passage at this position (from 1): 1 / (constant + position).</summary>
    public static double Contribution(int position, int constant) => 1.0 / (constant + position);

    /// <summary>
    /// Fuses the lexical and vector lists (source IDs, best first). Only the first <paramref name="candidates"/> of
    /// each list take part. RRF(d) = sum, over the lists that contain d, of 1 / (constant + position), added lexical
    /// first. Sorted by RRF score (highest first), then by the best position in either list, then by source ID
    /// (ordinal), so ties always come out in the same order.
    /// </summary>
    public static IReadOnlyList<FusedPassage> Fuse(
        IReadOnlyList<string> lexical, IReadOnlyList<string> vector, int constant = RrfConstant, int candidates = Candidates)
    {
        var lexicalRanks = Ranks(lexical, candidates);
        var vectorRanks = Ranks(vector, candidates);
        var ids = lexicalRanks.Keys.Concat(vectorRanks.Keys).Distinct(StringComparer.Ordinal);

        var fused = ids.Select(id =>
        {
            int? lexicalRank = lexicalRanks.TryGetValue(id, out var l) ? l : null;
            int? vectorRank = vectorRanks.TryGetValue(id, out var v) ? v : null;
            var score = 0.0;
            if (lexicalRank is { } lr) score += Contribution(lr, constant);
            if (vectorRank is { } vr) score += Contribution(vr, constant);
            return new FusedPassage(id, score, lexicalRank, vectorRank);
        }).ToList();

        fused.Sort((x, y) =>
        {
            var byScore = y.Score.CompareTo(x.Score);
            if (byScore != 0) return byScore;
            var byBest = x.BestRank.CompareTo(y.BestRank);
            return byBest != 0 ? byBest : string.CompareOrdinal(x.SourceId, y.SourceId);
        });
        return fused;
    }

    private static Dictionary<string, int> Ranks(IReadOnlyList<string> list, int candidates)
    {
        var ranks = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (id, index) in list.Take(candidates).Select((id, index) => (id, index)))
        {
            ranks.TryAdd(id, index + 1);
        }

        return ranks;
    }
}
