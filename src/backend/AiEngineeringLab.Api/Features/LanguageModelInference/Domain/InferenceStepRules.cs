namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>
/// Turns the tokens the runtime reported into the steps of the lab's trace. Nothing is repaired, reconstructed or
/// renormalized: the values are the reported ones, converted from log probabilities, and anything incomplete gets a
/// warning.
/// </summary>
public static class InferenceStepRules
{
    /// <summary>Tolerance for comparing probabilities and for rounding errors around 0 and 1.</summary>
    public const double Tolerance = 1e-6;

    /// <summary>The replacement character, which llama.cpp and Ollama put in place of an incomplete UTF-8 character.</summary>
    private const char ReplacementCharacter = '\uFFFD';

    /// <summary>One step: probabilities, the chosen piece's position, the probability of the tokens not shown and the warnings.</summary>
    public static InferenceStep Build(int index, ReportedToken token)
    {
        var candidates = token.Candidates
            .Select(item => new InferenceCandidate(item.Text, item.Bytes, item.LogProbability, Math.Exp(item.LogProbability)))
            .ToList();

        var probability = Math.Exp(token.LogProbability);
        var warnings = new List<string>();

        if (token.Text.Contains(ReplacementCharacter) || candidates.Any(candidate => candidate.Text.Contains(ReplacementCharacter)))
        {
            warnings.Add(InferenceWarnings.ReplacementCharacter);
        }

        if (token.Text.Length == 0 || candidates.Any(candidate => candidate.Text.Length == 0))
        {
            warnings.Add(InferenceWarnings.EmptyPiece);
        }

        var (rank, ambiguous) = FindSelectedRank(token.Text, token.Bytes, probability, candidates);
        if (ambiguous) warnings.Add(InferenceWarnings.AmbiguousSelection);

        // The probability left for the tokens not shown, before any rounding. Tiny negative values are rounding
        // errors; anything more negative, or a probability above 1, means the reported numbers are not consistent.
        var other = 1 - candidates.Sum(candidate => candidate.Probability);
        var invalid =
            !double.IsFinite(probability) || probability > 1 + Tolerance ||
            candidates.Any(candidate => !double.IsFinite(candidate.Probability) || candidate.Probability > 1 + Tolerance) ||
            other < -Tolerance;
        if (invalid) warnings.Add(InferenceWarnings.InvalidProbability);

        return new InferenceStep(
            index,
            token.Text,
            token.Bytes,
            token.LogProbability,
            probability,
            candidates,
            ambiguous ? null : rank,
            invalid ? null : Math.Max(0, other),
            warnings);
    }

    /// <summary>
    /// Warnings about the whole trace. The runtime counts tokens; a step that ends inside a character is merged with the
    /// next one, and stop tokens are counted but not returned. The difference cannot say which steps are affected, only
    /// that some are.
    /// </summary>
    public static IReadOnlyList<string> TraceWarnings(int? reportedCount, int steps) =>
        reportedCount is { } count && count != steps ? [InferenceWarnings.CountMismatch] : [];

    /// <summary>The reported reason when the lab knows it; anything else is unknown, never guessed.</summary>
    public static string StopReason(string? reported) => reported switch
    {
        InferenceStopReasons.Length => InferenceStopReasons.Length,
        InferenceStopReasons.Stop => InferenceStopReasons.Stop,
        _ => InferenceStopReasons.Unknown,
    };

    /// <summary>
    /// The position of the chosen piece among the candidates. A candidate matches when its text, bytes and probability
    /// are the same (probability within <see cref="Tolerance"/>). No match and no candidate with the same text: the
    /// chosen piece is outside the list. More than one match, or a candidate with the same text but other numbers:
    /// the piece cannot be told apart, so the position is unknown (ambiguous).
    /// </summary>
    public static (int? Rank, bool Ambiguous) FindSelectedRank(
        string text, IReadOnlyList<int>? bytes, double probability, IReadOnlyList<InferenceCandidate> candidates)
    {
        var matches = new List<int>();
        var sameText = 0;
        for (var i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            if (candidate.Text != text) continue;
            sameText++;
            if (SameBytes(candidate.Bytes, bytes) && Math.Abs(candidate.Probability - probability) <= Tolerance) matches.Add(i);
        }

        return matches.Count switch
        {
            1 when sameText == 1 => (matches[0], false),
            0 when sameText == 0 => (null, false),
            _ => (null, true),
        };
    }

    private static bool SameBytes(IReadOnlyList<int>? a, IReadOnlyList<int>? b) =>
        a is null || b is null ? a is null && b is null : a.SequenceEqual(b);
}
