namespace AiEngineeringLab.Infrastructure.Files.Wikipedia;

/// <summary>The checked files, or the reason they are invalid. Without both, a file is missing.</summary>
public sealed record CorpusFilesResult(CorpusManifest? Manifest, string? Content, string? Reason);
