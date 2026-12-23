namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>One passage of the corpus, with everything needed to attribute it to its Wikipedia revision.</summary>
public sealed record CorpusRecord(
    string Id, string Language, string Title, string SourceUrl, string ArticleId, string RevisionId, string Theme, int ParagraphIndex,
    string Text, string TextSha256);
