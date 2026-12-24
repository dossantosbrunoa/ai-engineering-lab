using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces;
using AiEngineeringLab.Api.Features.VectorSearch.Application.Interfaces.Results;
using AiEngineeringLab.Api.Features.VectorSearch.Domain;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.VectorSearch.Infrastructure.Files;

/// <summary>
/// Reads the local corpus (corpus.jsonl and manifest.json) prepared by datasets/wikipedia/prepare_corpus.mjs, shared
/// with LAB-005 (ADR-014). Fields this lab does not use (revision, subject, paragraph position) are ignored. It only
/// reads and validates; it never downloads, writes or changes text (ADR-007).
/// </summary>
public sealed class CorpusReader(IOptions<VectorSearchOptions> options, IHostEnvironment environment) : ICorpusReader
{
    private sealed record Manifest(string? Sha256, string? Source, string? Snapshot, string? Revision, int? Count);

    private sealed record Line(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("language")] string? Language,
        [property: JsonPropertyName("title")] string? Title,
        [property: JsonPropertyName("source_url")] string? SourceUrl,
        [property: JsonPropertyName("article_id")] string? ArticleId,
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

        return Parse(Encoding.UTF8.GetString(bytes), manifest.Count!.Value, source, snapshot, revision) switch
        {
            ({ } passages, null) => new(new Corpus(expectedSha.ToLowerInvariant(), source, snapshot, revision, passages), null, null),
            (_, var reason) => CorpusLoadResult.Invalid(reason!),
        };
    }

    /// <summary>
    /// Parses and checks every line: all fields present, language en or pt, matching text hash, unique IDs. Every
    /// passage keeps the dataset source, snapshot and revision of the manifest.
    /// </summary>
    public static (IReadOnlyList<CorpusPassage>? Passages, string? Reason) Parse(
        string content, int expectedCount, string source, string snapshot, string revision)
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
                    ArticleId: { Length: > 0 } articleId, Text: { Length: > 0 } passageText, TextSha256: { Length: 64 } textSha,
                })
            {
                return (null, Corpus.InvalidLine);
            }

            if (language is not ("en" or "pt")) return (null, Corpus.InvalidLanguage);
            if (!string.Equals(Sha256(Encoding.UTF8.GetBytes(passageText)), textSha, StringComparison.OrdinalIgnoreCase)) return (null, Corpus.InvalidChecksum);
            if (!ids.Add(id)) return (null, Corpus.DuplicatePassage);
            passages.Add(new CorpusPassage(new RecordSource(id, articleId, title, url, language, source, snapshot, revision), passageText));
        }

        return passages.Count == expectedCount ? (passages, null) : (null, Corpus.InvalidCount);
    }

    private static string Sha256(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
}
