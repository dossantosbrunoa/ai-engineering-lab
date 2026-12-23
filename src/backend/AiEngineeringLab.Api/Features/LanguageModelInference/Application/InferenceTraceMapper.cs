using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;
using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;
using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure.Ollama;

namespace AiEngineeringLab.Api.Features.LanguageModelInference.Application;

/// <summary>
/// Turns Ollama's generation answer into the lab's trace. Nothing is repaired, reconstructed or renormalized: the
/// values are the ones Ollama reported, converted from log probabilities, and anything incomplete gets a warning.
/// </summary>
public static class InferenceTraceMapper
{
    /// <summary>Tolerance for comparing probabilities and for rounding errors around 0 and 1.</summary>
    public const double Tolerance = 1e-6;

    /// <summary>The replacement character, which llama.cpp and Ollama put in place of an incomplete UTF-8 character.</summary>
    private const char ReplacementCharacter = '\uFFFD';

    /// <summary>
    /// The trace, or null when the answer lacks what every response must have (a finished generation with text and,
    /// for each step, a piece and a log probability). The caller reports null as INVALID_INFERENCE_RESPONSE.
    /// </summary>
    public static LanguageModelInferenceResponse? Map(
        InferenceInput input,
        InferenceSettings settings,
        InferenceModel model,
        OllamaGenerateResponse answer)
    {
        if (answer.Done is not true || answer.Response is null) return null;

        var steps = new List<InferenceStep>();
        foreach (var (entry, index) in (answer.Logprobs ?? []).Select((entry, index) => (entry, index)))
        {
            var step = MapStep(index, entry);
            if (step is null) return null;
            steps.Add(step);
        }

        // Ollama counts tokens; a step that ends inside a character is merged with the next one, and stop tokens
        // are counted but not returned. The difference cannot say which steps are affected, only that some are.
        IReadOnlyList<string> traceWarnings = answer.EvalCount is { } count && count != steps.Count
            ? [InferenceWarnings.CountMismatch]
            : [];

        var stopReason = answer.DoneReason switch
        {
            InferenceStopReasons.Length => InferenceStopReasons.Length,
            InferenceStopReasons.Stop => InferenceStopReasons.Stop,
            _ => InferenceStopReasons.Unknown,
        };

        return new LanguageModelInferenceResponse(
            input,
            settings,
            model,
            answer.Response,
            steps,
            traceWarnings,
            stopReason,
            answer.DoneReason,
            answer.EvalCount,
            answer.PromptEvalCount,
            ToSeconds(answer.TotalDuration),
            ToSeconds(answer.LoadDuration));
    }

    /// <summary>Ollama reports durations in nanoseconds.</summary>
    public static double? ToSeconds(long? nanoseconds) => nanoseconds is { } value ? value / 1e9 : null;

    private static InferenceStep? MapStep(int index, OllamaTokenLogprob entry)
    {
        if (entry.Token is null || entry.Logprob is not { } logprob) return null;

        var candidates = new List<InferenceCandidate>();
        foreach (var item in entry.TopLogprobs ?? [])
        {
            if (item.Token is null || item.Logprob is not { } candidateLogprob) return null;
            candidates.Add(new InferenceCandidate(item.Token, item.Bytes, candidateLogprob, Math.Exp(candidateLogprob)));
        }

        var probability = Math.Exp(logprob);
        var warnings = new List<string>();

        if (entry.Token.Contains(ReplacementCharacter) || candidates.Any(candidate => candidate.Text.Contains(ReplacementCharacter)))
        {
            warnings.Add(InferenceWarnings.ReplacementCharacter);
        }

        if (entry.Token.Length == 0 || candidates.Any(candidate => candidate.Text.Length == 0))
        {
            warnings.Add(InferenceWarnings.EmptyPiece);
        }

        var (rank, ambiguous) = FindSelectedRank(entry.Token, entry.Bytes, probability, candidates);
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
            entry.Token,
            entry.Bytes,
            logprob,
            probability,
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
