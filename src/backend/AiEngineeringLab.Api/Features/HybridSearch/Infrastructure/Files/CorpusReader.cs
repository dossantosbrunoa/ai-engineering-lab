using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.HybridSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files;

/// <summary>
/// Reads the local corpus (corpus.jsonl and manifest.json) prepared by datasets/wikipedia/prepare_corpus.mjs, shared
/// with LAB-004 (ADR-014). It only reads and validates; it never downloads, writes or changes text (ADR-007). A copy
/// of LAB-004's reader, with the extra fields this lab uses (features do not import each other).
/// </summary>
public sealed class CorpusReader(IOptions<HybridSearchOptions> options, IHostEnvironment environment) : ICorpusReader
{
    private sealed record Manifest(string? Sha256, string? Source, string? Snapshot, string? Revision, int? Count);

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

    private static readonly JsonSerializerOptions ManifestJson = new(JsonSerializerDefaults.Web);

    // The corpus uses snake_case names; matching is exact, so a misspelled field leaves a value missing (invalid).
    private static readonly JsonSerializerOptions LineJson = new();

    public string Directory => Path.GetFullPath(options.Value.CorpusDirectory, environment.ContentRootPath);

    public async Task<CorpusLoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        var manifestPath = Path.Combine(Directory, "manifest.json");
        var corpusPath = Path.Combine(Directory, "corpus.jsonl");
        if (!File.Exists(manifestPath) || !File.Exists(corpusPath)) return CorpusLoadResult.Missing();

        Manifest? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<Manifest>(await File.ReadAllBytesAsync(manifestPath, cancellationToken), ManifestJson);
        }
        catch (JsonException)
        {
            return CorpusLoadResult.Invalid(Corpus.InvalidManifest);
        }

        if (manifest is not { Sha256: { Length: 64 } expectedSha, Source: { Length: > 0 } source, Snapshot: { Length: > 0 } snapshot, Revision: { Length: > 0 } revision, Count: > 0 })
        {
            return CorpusLoadResult.Invalid(Corpus.InvalidManifest);
        }

        var bytes = await File.ReadAllBytesAsync(corpusPath, cancellationToken);
        if (!string.Equals(Sha256(bytes), expectedSha, StringComparison.OrdinalIgnoreCase))
        {
            return CorpusLoadResult.Invalid(Corpus.InvalidChecksum);
        }

        return Parse(Encoding.UTF8.GetString(bytes), manifest.Count!.Value, source, snapshot) switch
        {
            ({ } passages, null) => new(new Corpus(expectedSha.ToLowerInvariant(), source, snapshot, revision, passages), null, null),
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
                return (null, Corpus.InvalidLine);
            }

            if (line is not
                {
                    Id: { Length: > 0 } id, Language: { } language, Title: { Length: > 0 } title, SourceUrl: { Length: > 0 } url,
                    ArticleId: { Length: > 0 } articleId, RevisionId: { Length: > 0 } revisionId, Theme: { } theme,
                    ParagraphIndex: >= 0 and var paragraphIndex, Text: { Length: > 0 } passageText, TextSha256: { Length: 64 } textSha,
                } || !Corpus.Themes.Contains(theme))
            {
                return (null, Corpus.InvalidLine);
            }

            if (language is not ("en" or "pt")) return (null, Corpus.InvalidLanguage);
            if (!string.Equals(Sha256(Encoding.UTF8.GetBytes(passageText)), textSha, StringComparison.OrdinalIgnoreCase)) return (null, Corpus.InvalidChecksum);
            if (!ids.Add(id)) return (null, Corpus.DuplicatePassage);
            passages.Add(new CorpusPassage(
                new PassageSource(id, articleId, title, url, language, theme, paragraphIndex, source, snapshot, revisionId), passageText));
        }

        return passages.Count == expectedCount && passages.Count >= Corpus.MinimumPassages ? (passages, null) : (null, Corpus.InvalidCount);
    }

    private static string Sha256(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
}
