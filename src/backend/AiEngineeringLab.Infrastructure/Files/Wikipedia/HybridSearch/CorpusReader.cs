using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AiEngineeringLab.Application.HybridRetrieval;
using AiEngineeringLab.Domain.HybridSearch;
using AiEngineeringLab.Domain.WikipediaCorpus;
using AiEngineeringLab.Infrastructure.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Infrastructure.Files.Wikipedia.HybridSearch;

/// <summary>
/// Reads the local corpus (corpus.jsonl and manifest.json) prepared by datasets/wikipedia/prepare_corpus.mjs, shared
/// with LAB-004 (ADR-014). It only reads and validates; it never downloads, writes or changes text (ADR-007). It
/// checks more fields than LAB-004's reader.
/// </summary>
public sealed class CorpusReader(IOptions<HybridSearchOptions> options, IHostEnvironment environment) : ICorpusReader
{
    private sealed record Line(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("language")] string? Language,
        [property: JsonPropertyName("title")] string? Title,
        [property: JsonPropertyName("source_url")] string? SourceUrl,
        [property: JsonPropertyName("article_id")] string? ArticleId,
        [property: JsonPropertyName("revision_id")] string? RevisionId,
        [property: JsonPropertyName("theme")] string? Theme,
        [property: JsonPropertyName("paragraph_index")] int? ParagraphIndex,
        [property: JsonPropertyName("text")] string? Text,
        [property: JsonPropertyName("text_sha256")] string? TextSha256);

    // The corpus uses snake_case names; matching is exact, so a misspelled field leaves a value missing (invalid).
    private static readonly JsonSerializerOptions LineJson = new();

    public string Directory => Path.GetFullPath(options.Value.CorpusDirectory, environment.ContentRootPath);

    public async Task<CorpusLoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        var files = await CorpusFiles.ReadAsync(Directory, cancellationToken);
        if (files.Reason is { } problem) return CorpusLoadResult.Invalid(problem);
        if (files.Manifest is not { } manifest) return CorpusLoadResult.Missing();

        return Parse(files.Content!, manifest.Count, manifest.Source, manifest.Snapshot) switch
        {
            ({ } passages, null) => new(new Corpus(manifest.Sha256, manifest.Source, manifest.Snapshot, manifest.Revision, passages), null, null),
            (_, var reason) => CorpusLoadResult.Invalid(reason!),
        };
    }

    /// <summary>
    /// Parses and checks every line: all fields present, a known subject, a paragraph index of 0 or more, language en
    /// or pt, matching text hash, unique IDs; then the count, which must match the manifest and be at least 20.
    /// Every passage keeps the dataset source and snapshot of the manifest, and its own Wikipedia revision.
    /// </summary>
    public static (IReadOnlyList<CorpusPassage>? Passages, string? Reason) Parse(
        string content, int expectedCount, string source, string snapshot)
    {
        var passages = new List<CorpusPassage>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var text in content.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            Line? line;
            try
            {
                line = JsonSerializer.Deserialize<Line>(text, LineJson);
            }
            catch (JsonException)
            {
                return (null, CorpusProblems.InvalidLine);
            }

            if (line is not
                {
                    Id: { Length: > 0 } id, Language: { } language, Title: { Length: > 0 } title, SourceUrl: { Length: > 0 } url,
                    ArticleId: { Length: > 0 } articleId, RevisionId: { Length: > 0 } revisionId, Theme: { } theme,
                    ParagraphIndex: >= 0 and var paragraphIndex, Text: { Length: > 0 } passageText, TextSha256: { Length: 64 } textSha,
                } || !Corpus.Themes.Contains(theme))
            {
                return (null, CorpusProblems.InvalidLine);
            }

            if (language is not ("en" or "pt")) return (null, CorpusProblems.InvalidLanguage);
            if (!string.Equals(CorpusFiles.Sha256(Encoding.UTF8.GetBytes(passageText)), textSha, StringComparison.OrdinalIgnoreCase)) return (null, CorpusProblems.InvalidChecksum);
            if (!ids.Add(id)) return (null, CorpusProblems.DuplicatePassage);
            passages.Add(new CorpusPassage(
                new PassageSource(id, articleId, title, url, language, theme, paragraphIndex, source, snapshot, revisionId), passageText));
        }

        return passages.Count == expectedCount && passages.Count >= Corpus.MinimumPassages ? (passages, null) : (null, CorpusProblems.InvalidCount);
    }
}
