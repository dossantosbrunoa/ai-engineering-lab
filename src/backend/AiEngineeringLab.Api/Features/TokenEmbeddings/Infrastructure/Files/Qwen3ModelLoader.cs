using System.Text.Json;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;
using static AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files.ModelFilesException;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files;

/// <summary>
/// Reads the supported Qwen3 checkpoint from the model folder: its configuration, the weights of the layers this lab
/// runs and single rows of the embedding table. The calculation is in <see cref="Qwen3PartialModel"/>.
/// </summary>
public static class Qwen3ModelLoader
{
    public const string EmbeddingTensor = "model.embed_tokens.weight";

    /// <summary>Reads config.json and rejects any checkpoint other than the supported one (MODEL_FILES_INVALID, config).</summary>
    public static Qwen3PartialModel.Config ReadConfig(string path, ModelSpec spec)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);
            var root = document.RootElement;
            int Int(string name) => root.GetProperty(name).GetInt32();
            var matches =
                root.GetProperty("model_type").GetString() == "qwen3"
                && root.GetProperty("torch_dtype").GetString() == "bfloat16"
                && Int("hidden_size") == spec.HiddenSize
                && Int("num_hidden_layers") == spec.LayersTotal
                && Int("num_attention_heads") == spec.AttentionHeads
                && Int("num_key_value_heads") == spec.KeyValueHeads
                && Int("head_dim") == spec.HeadDim
                && Int("intermediate_size") == spec.IntermediateSize
                && Int("vocab_size") == spec.VocabularyRows
                && spec.LayersRun <= spec.LayersTotal
                && spec.AttentionHeads % spec.KeyValueHeads == 0;
            if (!matches) throw Invalid(Reasons.Config, "config.json does not describe the supported checkpoint.");
            return new Qwen3PartialModel.Config(root.GetProperty("rope_theta").GetDouble(), root.GetProperty("rms_norm_eps").GetDouble());
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        {
            throw Invalid(Reasons.Config, "config.json does not have the expected layout.");
        }
    }

    /// <summary>
    /// Reads the tensors of layers 0 to LayersRun − 1, checking each dtype and shape. Cancellation is checked between
    /// tensors; a cancelled or failed load leaves nothing behind.
    /// </summary>
    public static Qwen3PartialModel Load(SafetensorsReader reader, ModelSpec spec, Qwen3PartialModel.Config config, CancellationToken cancellationToken)
    {
        int d = spec.HiddenSize, q = spec.AttentionHeads * spec.HeadDim, kv = spec.KeyValueHeads * spec.HeadDim, m = spec.IntermediateSize;
        var layers = new Qwen3PartialModel.Layer[spec.LayersRun];
        for (var i = 0; i < spec.LayersRun; i++)
        {
            var prefix = $"model.layers.{i}.";
            ushort[] Read(string name, params long[] shape)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return reader.ReadBf16(prefix + name, shape);
            }

            layers[i] = new Qwen3PartialModel.Layer(
                InputNorm: Bf16.Widen(Read("input_layernorm.weight", d)),
                PostAttentionNorm: Bf16.Widen(Read("post_attention_layernorm.weight", d)),
                QueryNorm: Bf16.Widen(Read("self_attn.q_norm.weight", spec.HeadDim)),
                KeyNorm: Bf16.Widen(Read("self_attn.k_norm.weight", spec.HeadDim)),
                Query: Read("self_attn.q_proj.weight", q, d),
                Key: Read("self_attn.k_proj.weight", kv, d),
                Value: Read("self_attn.v_proj.weight", kv, d),
                Output: Read("self_attn.o_proj.weight", d, q),
                Gate: Read("mlp.gate_proj.weight", m, d),
                Up: Read("mlp.up_proj.weight", m, d),
                Down: Read("mlp.down_proj.weight", d, m));
        }
        return new Qwen3PartialModel(spec, layers, config, id => ReadEmbeddingRow(reader, spec, id));
    }

    /// <summary>
    /// One row of the embedding table, widened to float32: the token's starting vector (state 0). Rows of IDs the
    /// tokenizer cannot produce (padding rows) are rejected.
    /// </summary>
    public static float[] ReadEmbeddingRow(SafetensorsReader reader, ModelSpec spec, int id)
    {
        if (id < 0 || id >= spec.ValidIdCount) throw new ArgumentOutOfRangeException(nameof(id), "Not a valid token ID.");
        return Bf16.Widen(reader.ReadBf16Row(EmbeddingTensor, id, spec.VocabularyRows, spec.HiddenSize));
    }
}
