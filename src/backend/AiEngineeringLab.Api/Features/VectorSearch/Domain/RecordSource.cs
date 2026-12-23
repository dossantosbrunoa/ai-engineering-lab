namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>Where a stored passage came from: its Wikipedia article and the dataset snapshot.</summary>
public sealed record RecordSource(
    string SourceId,
    string ArticleId,
    string Title,
    string SourceUrl,
    string Language,
    string DatasetSource,
    string DatasetSnapshot,
    string DatasetRevision);
