using Microsoft.Extensions.Hosting;
using AiEngineeringLab.Application.UseCases.TokenEmbeddings;
using AiEngineeringLab.Domain.TokenEmbeddings;
using AiEngineeringLab.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using static AiEngineeringLab.Application.UseCases.TokenEmbeddings.ModelFilesException;

namespace AiEngineeringLab.Infrastructure.Files.Qwen3;

/// <summary>
/// The model files and the loaded layers (ADR-010, lifecycle). Nothing is read at start-up, so the API starts without
/// the files. The first request opens the tokenizer and the safetensors file; these are cheap, need no gate and are
/// reused. The layers are loaded by the first Run layers request, inside the gate, and published only when complete:
/// a failed or cancelled load leaves nothing, and the next request starts over. The layers then stay loaded until the
/// API stops; there is no unload. A failure to open the files is not remembered, so files added later are found.
/// </summary>
public sealed class ModelHolder(IOptions<TokenEmbeddingsOptions> options, IHostEnvironment environment, ModelSpec spec)
    : IModelHolder, IDisposable
{
    /// <summary>The files the API reads. The download also keeps LICENSE and generation_config.json.</summary>
    public static readonly string[] RequiredFiles =
        ["config.json", "tokenizer.json", "tokenizer_config.json", "vocab.json", "merges.txt", "model.safetensors"];

    private readonly Lock filesLock = new();
    private ModelFiles? files;
    private volatile Qwen3PartialModel? model;

    private sealed record ModelFiles(QwenTokenizer Tokenizer, SafetensorsReader Reader, Qwen3PartialModel.Config Config);

    public ModelSpec Spec => spec;

    public string Directory => Path.GetFullPath(options.Value.ModelDirectory, environment.ContentRootPath);

    /// <summary>True once the layers are loaded (for tests and logs).</summary>
    public bool IsLoaded => model is not null;

    /// <summary>The tokenizer; throws <see cref="ModelFilesException"/>.</summary>
    public QwenTokenizer GetTokenizer() => GetFiles().Tokenizer;

    /// <summary>
    /// One row of the embedding table (<see cref="Qwen3ModelLoader.ReadEmbeddingRow"/>); throws
    /// <see cref="ModelFilesException"/>.
    /// </summary>
    public float[] ReadEmbeddingRow(int id) => Qwen3ModelLoader.ReadEmbeddingRow(GetFiles().Reader, spec, id);

    /// <summary>The tokenizer, the reader and the checked configuration; throws <see cref="ModelFilesException"/>.</summary>
    private ModelFiles GetFiles()
    {
        if (files is { } existing) return existing;
        lock (filesLock)
        {
            if (files is { } opened) return opened;

            var directory = Directory;
            var missing = RequiredFiles.Where(name => !File.Exists(Path.Combine(directory, name))).ToArray();
            if (missing.Length > 0) throw Missing(missing);

            var weightsPath = Path.Combine(directory, "model.safetensors");
            if (new FileInfo(weightsPath).Length != spec.SafetensorsSize)
                throw Invalid(Reasons.Size, "model.safetensors does not have the size of the pinned revision.");

            var config = Qwen3ModelLoader.ReadConfig(Path.Combine(directory, "config.json"), spec);
            var tokenizer = QwenTokenizerLoader.Load(directory);
            var reader = SafetensorsReader.Open(weightsPath);
            files = new ModelFiles(tokenizer, reader, config);
            return files;
        }
    }

    /// <summary>
    /// The loaded layers. Must be called while holding the lab's <c>TokenEmbeddingsGate</c>, which makes the load run
    /// once at a time.
    /// </summary>
    public Qwen3PartialModel GetOrLoadModel(CancellationToken cancellationToken)
    {
        if (model is { } loaded) return loaded;
        var opened = GetFiles();
        var created = Qwen3ModelLoader.Load(opened.Reader, spec, opened.Config, cancellationToken);
        model = created; // published only after every tensor was read and checked
        return created;
    }

    public void Dispose() => files?.Reader.Dispose();
}
