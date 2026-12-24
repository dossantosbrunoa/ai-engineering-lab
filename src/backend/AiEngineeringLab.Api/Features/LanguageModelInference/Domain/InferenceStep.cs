namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>
/// One generation step: the chosen piece, the candidates in the order reported, the chosen piece's position among
/// them (null when it is outside the list or cannot be told apart), the probability of the tokens not shown (null
/// when the step's numbers are invalid) and the warnings about incomplete data. It goes to the JSON as it is, so its
/// rules are static methods.
/// </summary>
public sealed record InferenceStep(
    int Index,
    string Text,
    IReadOnlyList<int>? Bytes,
    double LogProbability,
    double Probability,
    IReadOnlyList<ReportedToken> Candidates,
    int? SelectedRank,
    double? OtherProbability,
    IReadOnlyList<string> Warnings)
{
    // Warnings about data the runtime reported incompletely. The page translates them.
    public const string ReplacementCharacterWarning = "replacementCharacter";
    public const string EmptyPieceWarning = "emptyPiece";
    public const string AmbiguousSelectionWarning = "ambiguousSelection";
    public const string InvalidProbabilityWarning = "invalidProbability";

    /// <summary>Tolerance for comparing probabilities and for rounding errors around 0 and 1.</summary>
    public const double Tolerance = 1e-6;

    /// <summary>The replacement character, which llama.cpp and Ollama put in place of an incomplete UTF-8 character.</summary>
    private const char ReplacementCharacter = '\uFFFD';

    /// <summary>
    /// The step of a chosen token and its candidates: probabilities, the chosen piece's position, the probability of the
    /// tokens not shown and the warnings. Nothing is repaired, reconstructed or renormalized: the values are the
    /// reported ones, converted from log probabilities, and anything incomplete gets a warning.
    /// </summary>
    public static InferenceStep From(int index, ReportedToken chosen, IReadOnlyList<ReportedToken> candidates)
    {
        var warnings = new List<string>();
        if (chosen.Text.Contains(ReplacementCharacter) || candidates.Any(candidate => candidate.Text.Contains(ReplacementCharacter)))
        {
            warnings.Add(ReplacementCharacterWarning);
        }

        if (chosen.Text.Length == 0 || candidates.Any(candidate => candidate.Text.Length == 0))
        {
            warnings.Add(EmptyPieceWarning);
        }

        var (rank, ambiguous) = FindSelectedRank(chosen, candidates);
        if (ambiguous) warnings.Add(AmbiguousSelectionWarning);

        // The probability left for the tokens not shown, before any rounding. Tiny negative values are rounding
        // errors; anything more negative, or a probability above 1, means the reported numbers are not consistent.
        var other = 1 - candidates.Sum(candidate => candidate.Probability);
        var invalid = IsInvalid(chosen) || candidates.Any(IsInvalid) || other < -Tolerance;
        if (invalid) warnings.Add(InvalidProbabilityWarning);

        return new InferenceStep(
            index,
            chosen.Text,
            chosen.Bytes,
            chosen.LogProbability,
            chosen.Probability,
            candidates,
            ambiguous ? null : rank,
            invalid ? null : Math.Max(0, other),
            warnings);
    }

    /// <summary>
    /// The position of the chosen piece among the candidates. A candidate matches when its text, bytes and probability
    /// are the same (probability within <see cref="Tolerance"/>). No match and no candidate with the same text: the
    /// chosen piece is outside the list. More than one match, or a candidate with the same text but other numbers:
    /// the piece cannot be told apart, so the position is unknown (ambiguous).
    /// </summary>
    public static (int? Rank, bool Ambiguous) FindSelectedRank(ReportedToken chosen, IReadOnlyList<ReportedToken> candidates)
    {
        var matches = new List<int>();
        var sameText = 0;
        for (var i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            if (candidate.Text != chosen.Text) continue;
            sameText++;
            if (SameBytes(candidate.Bytes, chosen.Bytes) && Math.Abs(candidate.Probability - chosen.Probability) <= Tolerance) matches.Add(i);
        }

        return matches.Count switch
        {
            1 when sameText == 1 => (matches[0], false),
            0 when sameText == 0 => (null, false),
            _ => (null, true),
        };
    }

    private static bool IsInvalid(ReportedToken token) => !double.IsFinite(token.Probability) || token.Probability > 1 + Tolerance;

    private static bool SameBytes(IReadOnlyList<int>? a, IReadOnlyList<int>? b) =>
        a is null || b is null ? a is null && b is null : a.SequenceEqual(b);
}

/// <summary>
/// A token as the runtime reported it, chosen or candidate. <c>Bytes</c> is null when it was not reported.
/// <c>Probability</c> = exp(<c>LogProbability</c>), not rounded.
/// </summary>
public sealed record ReportedToken(string Text, IReadOnlyList<int>? Bytes, double LogProbability)
{
    public double Probability { get; } = Math.Exp(LogProbability);
}
