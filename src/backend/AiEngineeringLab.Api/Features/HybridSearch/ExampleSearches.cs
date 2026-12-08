using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace AiEngineeringLab.Api.Features.HybridSearch;

/// <summary>One judged example search: its exact text and the passages the project judged (unlisted ones are not relevant).</summary>
public sealed record ExampleSearch(string Id, string Text, string Language, string Category, IReadOnlyList<JudgedPassage> Judgments);

public sealed record ExampleFile(string CorpusSha256, IReadOnlyList<ExampleSearch> Examples);

/// <summary>The example file, or the stable reason it cannot be used (<see cref="ExamplesUnavailableReasons"/>).</summary>
public sealed record ExampleLoadResult(ExampleFile? File, string? Unavailable);

/// <summary>
/// Reads evaluation_queries.json from the corpus folder (committed: it holds no Wikipedia text). It is small, so it is
/// read and validated again on every status and search request. Problems with it are never errors: the search still
/// works, and the page says why the examples are not offered.
/// </summary>
public sealed class ExampleSearches(IOptions<HybridSearchOptions> options, IHostEnvironment environment)
{
    public const string FileName = "evaluation_queries.json";

    /// <summary>The categories of the specification's quotas.</summary>
    public static readonly IReadOnlyList<string> Categories = ["exact", "other-words", "other-language", "name-and-other-words", "no-relevant"];

    private sealed record FileJson(
        [property: JsonPropertyName("corpus_sha256")] string? CorpusSha256,
        [property: JsonPropertyName("examples")] IReadOnlyList<ExampleJson?>? Examples);

    private sealed record ExampleJson(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("text")] string? Text,
        [property: JsonPropertyName("language")] string? Language,
        [property: JsonPropertyName("category")] string? Category,
        [property: JsonPropertyName("judgments")] IReadOnlyList<JudgmentJson?>? Judgments);

    private sealed record JudgmentJson(
        [property: JsonPropertyName("source_id")] string? SourceId,
        [property: JsonPropertyName("grade")] int? Grade);

    private static readonly JsonSerializerOptions Json = new();

    public async Task<ExampleLoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(Path.GetFullPath(options.Value.CorpusDirectory, environment.ContentRootPath), FileName);
        if (!File.Exists(path)) return new(null, ExamplesUnavailableReasons.Missing);
        return Parse(await File.ReadAllBytesAsync(path, cancellationToken));
    }

    /// <summary>
    /// Checks the file on its own: valid JSON, a corpus SHA-256, and for each example a unique ID, a unique exact text,
    /// en or pt, a known category and judgments with a source ID and a grade of 1 or 2, each passage at most once.
    /// </summary>
    public static ExampleLoadResult Parse(byte[] bytes)
    {
        FileJson? file;
        try
        {
            file = JsonSerializer.Deserialize<FileJson>(bytes, Json);
        }
        catch (JsonException)
        {
            return Invalid();
        }

        if (file is not { CorpusSha256: { Length: 64 } sha, Examples: { Count: > 0 } items }) return Invalid();

        var examples = new List<ExampleSearch>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var texts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (item is not { Id: { Length: > 0 } id, Text: { Length: > 0 } text, Language: "en" or "pt", Category: { } category, Judgments: { } judgments } ||
                !Categories.Contains(category) || HybridSearchValidator.ValidateText(text).Count > 0 || !ids.Add(id) || !texts.Add(text))
            {
                return Invalid();
            }

            var judged = new List<JudgedPassage>();
            var sources = new HashSet<string>(StringComparer.Ordinal);
            foreach (var judgment in judgments)
            {
                if (judgment is not { SourceId: { Length: > 0 } sourceId, Grade: 1 or 2 } || !sources.Add(sourceId)) return Invalid();
                judged.Add(new JudgedPassage(sourceId, judgment.Grade!.Value));
            }

            examples.Add(new ExampleSearch(id, text, item.Language!, category, judged));
        }

        return new(new ExampleFile(sha.ToLowerInvariant(), examples), null);
    }

    /// <summary>
    /// Checks the file against the stored collection: it must have been judged for the stored corpus, and every judged
    /// passage must be stored. Returns null when the examples can be used.
    /// </summary>
    public static string? CheckAgainst(ExampleFile file, string storedCorpusSha256, IReadOnlySet<string> storedSourceIds)
    {
        if (!string.Equals(file.CorpusSha256, storedCorpusSha256, StringComparison.OrdinalIgnoreCase)) return ExamplesUnavailableReasons.CorpusMismatch;
        return file.Examples.SelectMany(example => example.Judgments).All(judgment => storedSourceIds.Contains(judgment.SourceId))
            ? null
            : ExamplesUnavailableReasons.UnknownPassage;
    }

    private static ExampleLoadResult Invalid() => new(null, ExamplesUnavailableReasons.Invalid);
}
