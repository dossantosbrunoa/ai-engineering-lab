using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.HybridSearch.Infrastructure;

/// <summary>One passage of the corpus, with everything needed to attribute it to its Wikipedia revision.</summary>
public sealed record CorpusRecord(
    string Id, string Language, string Title, string SourceUrl, string ArticleId, string RevisionId, string Theme, int ParagraphIndex,
    string Text, string TextSha256);

/// <summary>The validated corpus: its records in file order and the identity of its source.</summary>
public sealed record Corpus(string Sha256, string Source, string Snapshot, string Revision, IReadOnlyList<CorpusRecord> Records);

/// <summary>The corpus, or why it cannot be used: CORPUS_MISSING or CORPUS_INVALID with a stable reason.</summary>
public sealed record CorpusLoadResult(Corpus? Corpus, string? ErrorCode, string? Reason)
{
    public static CorpusLoadResult Missing() => new(null, HybridSearchErrorCodes.CorpusMissing, null);

    public static CorpusLoadResult Invalid(string reason) => new(null, HybridSearchErrorCodes.CorpusInvalid, reason);
}

/// <summary>Stable values of the CORPUS_INVALID reason parameter (LAB-004's).</summary>
public static class CorpusInvalidReasons
{
    public const string Manifest = "manifest";
    public const string Checksum = "checksum";
    public const string Line = "line";
    public const string Duplicate = "duplicate";
    public const string Language = "language";
    public const string Count = "count";
}

/// <summary>
/// Reads the local corpus (corpus.jsonl and manifest.json) prepared by datasets/wikipedia/prepare_corpus.mjs, shared
/// with LAB-004 (ADR-014). It only reads and validates; it never downloads, writes or changes text (ADR-007). A copy
/// of LAB-004's reader, with the extra fields this lab uses (features do not import each other).
/// </summary>
public sealed class CorpusReader(IOptions<HybridSearchOptions> options, IHostEnvironment environment)
{
    /// <summary>The ten subject names of datasets/wikipedia/article_selection.json.</summary>
    public static readonly IReadOnlySet<string> Themes = new HashSet<string>(StringComparer.Ordinal)
    {
        "geography", "computer-science", "astronomy", "biology", "history", "energy", "physics", "chemistry", "mathematics", "engineering",
    };

    /// <summary>The fewest passages a usable corpus has, so the vector list always fills its 20 candidates.</summary>
    public const int MinimumCount = HybridSearchLimits.Candidates;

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
            return CorpusLoadResult.Invalid(CorpusInvalidReasons.Manifest);
        }

        if (manifest is not { Sha256: { Length: 64 } expectedSha, Source: { Length: > 0 } source, Snapshot: { Length: > 0 } snapshot, Revision: { Length: > 0 } revision, Count: > 0 })
        {
            return CorpusLoadResult.Invalid(CorpusInvalidReasons.Manifest);
        }

        var bytes = await File.ReadAllBytesAsync(corpusPath, cancellationToken);
        if (!string.Equals(Sha256(bytes), expectedSha, StringComparison.OrdinalIgnoreCase))
        {
            return CorpusLoadResult.Invalid(CorpusInvalidReasons.Checksum);
        }

        return Parse(Encoding.UTF8.GetString(bytes), manifest.Count!.Value) switch
        {
            ({ } records, null) => new(new Corpus(expectedSha.ToLowerInvariant(), source, snapshot, revision, records), null, null),
            (_, var reason) => CorpusLoadResult.Invalid(reason!),
        };
    }

    /// <summary>
    /// Parses and checks every line: all fields present, a known subject, a paragraph index of 0 or more, language en
    /// or pt, matching text hash, unique IDs; then the count, which must match the manifest and be at least 20.
    /// </summary>
    public static (IReadOnlyList<CorpusRecord>? Records, string? Reason) Parse(string content, int expectedCount)
    {
        var records = new List<CorpusRecord>();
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
                return (null, CorpusInvalidReasons.Line);
            }

            if (line is not
                {
                    Id: { Length: > 0 } id, Language: { } language, Title: { Length: > 0 } title, SourceUrl: { Length: > 0 } url,
                    ArticleId: { Length: > 0 } articleId, RevisionId: { Length: > 0 } revisionId, Theme: { } theme,
                    ParagraphIndex: >= 0 and var paragraphIndex, Text: { Length: > 0 } passage, TextSha256: { Length: 64 } textSha,
                } || !Themes.Contains(theme))
            {
                return (null, CorpusInvalidReasons.Line);
            }

            if (language is not ("en" or "pt")) return (null, CorpusInvalidReasons.Language);
            if (!string.Equals(Sha256(Encoding.UTF8.GetBytes(passage)), textSha, StringComparison.OrdinalIgnoreCase)) return (null, CorpusInvalidReasons.Checksum);
            if (!ids.Add(id)) return (null, CorpusInvalidReasons.Duplicate);
            records.Add(new CorpusRecord(id, language, title, url, articleId, revisionId, theme, paragraphIndex, passage, textSha));
        }

        return records.Count == expectedCount && records.Count >= MinimumCount ? (records, null) : (null, CorpusInvalidReasons.Count);
    }

    private static string Sha256(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
}
