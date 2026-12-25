using AiEngineeringLab.Domain.TokenEmbeddings;

namespace AiEngineeringLab.Application.UseCases.TokenEmbeddings;

/// <summary>The tokens of both sentences.</summary>
public sealed record TokenizeResult(ModelIdentity Model, SentenceTokens A, SentenceTokens B);
