namespace AiEngineeringLab.Api.Features.VectorSearch.Domain;

/// <summary>One passage of the corpus, with everything needed to attribute it to its Wikipedia article.</summary>
public sealed record CorpusRecord(string Id, string Language, string Title, string SourceUrl, string ArticleId, string Text, string TextSha256);
