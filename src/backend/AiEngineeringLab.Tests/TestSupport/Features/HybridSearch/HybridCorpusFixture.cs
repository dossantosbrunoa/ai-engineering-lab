using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files;

namespace AiEngineeringLab.Tests.TestSupport.Features.HybridSearch;

/// <summary>A corpus written for the tests, with this lab's fields; no Wikipedia text.</summary>
public static class HybridCorpusFixture
{
    public static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    public static string Line(string id, string language, string text, (string Field, object? Value)? change = null)
    {
        var line = new Dictionary<string, object?>
        {
            ["id"] = id, ["language"] = language, ["title"] = $"Fixture {id}", ["source_url"] = $"https://example.org/{id}",
            ["article_id"] = id.Split(':')[1], ["revision_id"] = "70" + id.Split(':')[1], ["theme"] = "astronomy", ["paragraph_index"] = 1,
            ["text"] = text, ["text_sha256"] = Sha(text),
        };
        if (change is { } c)
        {
            if (c.Value is null) line.Remove(c.Field);
            else line[c.Field] = c.Value;
        }

        return JsonSerializer.Serialize(line);
    }

    /// <summary>A passage as the lab stores it, where only its ID and text matter to the test.</summary>
    public static CorpusPassage Passage(string sourceId, string content) => new(
        new PassageSource(sourceId, "1", "Fixture", "https://example.org", "en", "astronomy", 0, "fixture", "fixture", "1"), content);

    public static string[] Lines(int count) =>
        [.. Enumerable.Range(1, count).Select(i => Line($"{(i % 2 == 1 ? "en" : "pt")}:{i}:0:f{i}", i % 2 == 1 ? "en" : "pt", $"Fixture passage number {i} written for tests."))];

    /// <summary>Writes corpus.jsonl, a matching manifest.json and, optionally, an example file to a new temporary folder.</summary>
    public static string Write(IReadOnlyList<string> lines, string? examples = null)
    {
        var directory = Directory.CreateTempSubdirectory("lab005-corpus-").FullName;
        var corpus = string.Join('\n', lines) + "\n";
        File.WriteAllText(Path.Combine(directory, "corpus.jsonl"), corpus, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(directory, "manifest.json"), JsonSerializer.Serialize(new
        {
            sha256 = Sha(corpus), source = "wikipedia-revisions", snapshot = "2025-01-01T00:00:00Z", revision = new string('c', 64), count = lines.Count,
        }));
        if (examples is not null) File.WriteAllText(Path.Combine(directory, ExampleSearchesReader.FileName), examples);
        return directory;
    }
}
