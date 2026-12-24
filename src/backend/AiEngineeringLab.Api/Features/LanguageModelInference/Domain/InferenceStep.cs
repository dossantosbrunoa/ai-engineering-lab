namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>
/// One generation step: the chosen piece, the candidates in the order reported, the chosen piece's position among
/// them (null when it is outside the list or cannot be told apart), the probability of the tokens not shown (null
/// when the step's numbers are invalid) and the warnings about incomplete data.
/// </summary>
public sealed record InferenceStep(
    int Index,
    string Text,
    IReadOnlyList<int>? Bytes,
    double LogProbability,
    double Probability,
    IReadOnlyList<InferenceCandidate> Candidates,
    int? SelectedRank,
    double? OtherProbability,
    IReadOnlyList<string> Warnings);
