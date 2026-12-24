namespace AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;

/// <summary>The digest that identifies the exact model files, or a stable error code.</summary>
public sealed record ModelDigestResult(string? Digest, string? ErrorCode);
