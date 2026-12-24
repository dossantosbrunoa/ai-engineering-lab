using AiEngineeringLab.Api.Features.TextEmbeddings.Endpoints;

namespace AiEngineeringLab.Api.Features.TextEmbeddings.Application.Results;

/// <summary>The response, or the stable error code to send back.</summary>
public sealed record TextEmbeddingsOutcome(TextEmbeddingsResponse? Response, string? ErrorCode);
