using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files;

namespace AiEngineeringLab.Tests.Features.TokenEmbeddings;

/// <summary>Paths and shapes of the committed LAB-007 fixtures (Fixtures/TokenEmbeddings/README.md).</summary>
public static class TokenEmbeddingsFixtures
{
    public static string Folder(params string[] parts) =>
        RepositoryFile(["src", "backend", "AiEngineeringLab.Tests", "Fixtures", "TokenEmbeddings", .. parts]);

    public static string TokenizerFolder => Folder("qwen3-tokenizer");

    public static string TinyFolder => Folder("tiny-qwen3");

    /// <summary>The tiny checkpoint's shape. It runs 2 of its 3 layers, as the lab runs 8 of 28.</summary>
    public static ModelSpec TinySpec => new(
        Name: "tiny-qwen3",
        Revision: "test",
        HiddenSize: 64,
        AttentionHeads: 4,
        KeyValueHeads: 2,
        HeadDim: 16,
        IntermediateSize: 128,
        LayersTotal: 3,
        LayersRun: 2,
        VocabularyRows: 512,
        ValidIdCount: 512,
        SafetensorsSize: new FileInfo(Path.Combine(TinyFolder, "model.safetensors")).Length);

    private static readonly Lazy<QwenTokenizer> SharedTokenizer = new(() => QwenTokenizerLoader.Load(TokenizerFolder));

    /// <summary>The real Qwen tokenizer, built from the committed files.</summary>
    public static QwenTokenizer Tokenizer => SharedTokenizer.Value;

    /// <summary>
    /// A model folder for the API: the committed tokenizer files with the tiny checkpoint's config and weights. Texts of
    /// digits and spaces ("1 2 1 2") give IDs below 512, which the tiny table has rows for.
    /// </summary>
    public static string CreateTinyModelFolder()
    {
        var folder = Directory.CreateTempSubdirectory("lab007-model-").FullName;
        foreach (var name in new[] { "vocab.json", "merges.txt", "tokenizer.json", "tokenizer_config.json" })
            File.Copy(Path.Combine(TokenizerFolder, name), Path.Combine(folder, name));
        File.Copy(Path.Combine(TinyFolder, "config.json"), Path.Combine(folder, "config.json"));
        File.Copy(Path.Combine(TinyFolder, "model.safetensors"), Path.Combine(folder, "model.safetensors"));
        return folder;
    }

    /// <summary>Writes a .safetensors file with the given header JSON and data bytes (for malformed-file tests).</summary>
    public static string WriteSafetensors(string headerJson, byte[] data, ulong? declaredHeaderLength = null)
    {
        var header = Encoding.UTF8.GetBytes(headerJson);
        var path = Path.Combine(Directory.CreateTempSubdirectory("lab007-st-").FullName, "model.safetensors");
        using var stream = File.Create(path);
        Span<byte> length = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64LittleEndian(length, declaredHeaderLength ?? (ulong)header.Length);
        stream.Write(length);
        stream.Write(header);
        stream.Write(data);
        return path;
    }

    public static JsonDocument ReadJson(string path) => JsonDocument.Parse(File.ReadAllText(path));

    public static string RepositoryFile(params string[] parts)
    {
        var relative = Path.Combine(parts);
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Path.Exists(Path.Combine(directory.FullName, relative))) directory = directory.Parent;
        Assert.NotNull(directory);
        return Path.Combine(directory.FullName, relative);
    }
}
