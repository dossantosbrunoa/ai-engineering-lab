namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>One passage of the corpus: its text and where it came from.</summary>
public sealed record CorpusPassage(RecordSource Source, string Content)
{
    public string SourceId => Source.SourceId;
}

/// <summary>Where a passage came from: its Wikipedia article and the dataset snapshot.</summary>
public sealed record RecordSource(
    string SourceId,
    string ArticleId,
    string Title,
    string SourceUrl,
    string Language,
    string DatasetSource,
    string DatasetSnapshot,
    string DatasetRevision);
