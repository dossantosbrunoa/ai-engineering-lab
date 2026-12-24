namespace AiEngineeringLab.Api.Features.HybridSearch.Domain;

/// <summary>
/// One passage of the corpus: its text and where it came from. It is the same passage in the corpus file and in the
/// database, identified by its source ID. <c>Id</c> is the database's own number, 0 while the passage is not stored.
/// </summary>
public sealed record CorpusPassage(PassageSource Source, string Content, long Id = 0)
{
    /// <summary>Characters of a passage sent with each result; the title links to the whole article.</summary>
    public const int TextStartLength = 300;

    public string SourceId => Source.SourceId;

    /// <summary>
    /// The first characters of the passage, shown with each result. The cut never leaves half of a character that takes
    /// two UTF-16 code units.
    /// </summary>
    public string TextStart
    {
        get
        {
            if (Content.Length <= TextStartLength) return Content;
            var length = char.IsHighSurrogate(Content[TextStartLength - 1]) ? TextStartLength - 1 : TextStartLength;
            return Content[..length];
        }
    }
}

/// <summary>Where a passage came from: its Wikipedia article, revision and subject.</summary>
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
