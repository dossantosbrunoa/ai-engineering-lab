namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>Where a stored passage came from: its Wikipedia article, revision and subject.</summary>
public sealed record PassageSource(
    string SourceId,
    string ArticleId,
    string Title,
    string SourceUrl,
    string Language,
    string Theme,
    int ParagraphIndex,
    string DatasetSource,
    string DatasetSnapshot,
    string DatasetRevision);
