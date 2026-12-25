using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AiEngineeringLab.Domain.WikipediaCorpus;

namespace AiEngineeringLab.Infrastructure.Files.Wikipedia;

/// <summary>
/// Reads the two files of the corpus prepared by datasets/wikipedia/prepare_corpus.mjs, corpus.jsonl and manifest.json,
/// and checks the manifest and the SHA-256 of the corpus. Each reader checks the lines, because the labs use different
/// fields. It only reads; it never downloads, writes or changes text (ADR-007).
/// </summary>
public static class CorpusFiles
{
    private sealed record ManifestJson(string? Sha256, string? Source, string? Snapshot, string? Revision, int? Count);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task<CorpusFilesResult> ReadAsync(string directory, CancellationToken cancellationToken)
    {
        var manifestPath = Path.Combine(directory, "manifest.json");
        var corpusPath = Path.Combine(directory, "corpus.jsonl");
        if (!File.Exists(manifestPath) || !File.Exists(corpusPath)) return new(null, null, null);

        ManifestJson? manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<ManifestJson>(await File.ReadAllBytesAsync(manifestPath, cancellationToken), Json);
        }
        catch (JsonException)
        {
            return new(null, null, CorpusProblems.InvalidManifest);
        }

        if (manifest is not { Sha256: { Length: 64 } sha256, Source: { Length: > 0 } source, Snapshot: { Length: > 0 } snapshot, Revision: { Length: > 0 } revision, Count: > 0 and var count })
        {
            return new(null, null, CorpusProblems.InvalidManifest);
        }

        var bytes = await File.ReadAllBytesAsync(corpusPath, cancellationToken);
        if (!string.Equals(Sha256(bytes), sha256, StringComparison.OrdinalIgnoreCase)) return new(null, null, CorpusProblems.InvalidChecksum);

        return new(new CorpusManifest(sha256.ToLowerInvariant(), source, snapshot, revision, count), Encoding.UTF8.GetString(bytes), null);
    }

    public static string Sha256(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
}
