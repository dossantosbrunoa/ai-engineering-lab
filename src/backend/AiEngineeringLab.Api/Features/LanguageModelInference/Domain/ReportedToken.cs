namespace AiEngineeringLab.Api.Features.LanguageModelInference.Domain;

/// <summary>
/// A token as the runtime reported it, before any calculation. <c>Bytes</c> is null when it was not reported.
/// <c>Candidates</c> are the most likely tokens of the same step, in the order reported; a candidate has none.
/// </summary>
public sealed record ReportedToken(string Text, IReadOnlyList<int>? Bytes, double LogProbability, IReadOnlyList<ReportedToken> Candidates);
