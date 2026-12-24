using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AiEngineeringLab.Tests.TestSupport.Features.VectorSearch;

/// <summary>Corpus files written by the tests. The texts are project-written fixtures, not Wikipedia text.</summary>
public static class CorpusFixture
{
    public static string Sha(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    public static string Line(string id, string language, string text, string? textSha = null) => JsonSerializer.Serialize(new Dictionary<string, string>
    {
        ["id"] = id,
        ["language"] = language,
        ["title"] = $"Fixture {id}",
        ["source_url"] = $"https://example.org/{id}",
        ["article_id"] = id.Split(':')[1],
        ["text"] = text,
        ["text_sha256"] = textSha ?? Sha(text),
    });

    /// <summary>Lines "en:1:a", "pt:2:b", ... with short project-written texts.</summary>
    public static string[] Lines(int count) =>
        [.. Enumerable.Range(1, count).Select(i => Line($"{(i % 2 == 1 ? "en" : "pt")}:{i}:fixture{i}", i % 2 == 1 ? "en" : "pt", $"Fixture passage number {i} written for tests."))];

    /// <summary>Writes corpus.jsonl and a matching manifest.json to a new temporary folder and returns its path.</summary>
    public static string Write(IReadOnlyList<string> lines, int? manifestCount = null, string? manifestSha = null)
    {
        var directory = Directory.CreateTempSubdirectory("lab004-corpus-").FullName;
        var corpus = string.Join('\n', lines) + "\n";
        File.WriteAllText(Path.Combine(directory, "corpus.jsonl"), corpus, new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(directory, "manifest.json"), JsonSerializer.Serialize(new
        {
            sha256 = manifestSha ?? Sha(corpus),
            source = "fixture/source",
            snapshot = "20240101",
            revision = "0123456789abcdef0123456789abcdef01234567",
            count = manifestCount ?? lines.Count,
        }));
        return directory;
    }
}
