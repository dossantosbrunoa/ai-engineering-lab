using System.Numerics;
using System.Text.Json;
using static AiEngineeringLab.Api.Features.TokenEmbeddings.ModelFilesException;

namespace AiEngineeringLab.Api.Features.TokenEmbeddings;

/// <summary>
/// The first layers of a Qwen3 decoder, written for this lab in plain C#: a simplified educational
/// reimplementation, not a general model runtime (ADR-010). It follows the architecture described by the checkpoint's
/// config.json and the Qwen3 technical report: RMSNorm, attention with grouped query heads, a causal mask, rotary
/// position embedding (RoPE) and RMSNorm of queries and keys, then a SwiGLU MLP. Weights stay in memory as BF16 and are
/// widened to float32 for the arithmetic. The embedding table is not kept in memory: the rows of the input tokens are
/// read from the file. The final norm and the output head are never read: this lab stops after LayersRun layers.
/// Code layer i (0 to 7) is UI layer i + 1 (1 to 8).
/// </summary>
public sealed class Qwen3PartialModel
{
    public const string EmbeddingTensor = "model.embed_tokens.weight";

    private readonly ModelSpec spec;
    private readonly SafetensorsReader reader;
    private readonly Layer[] layers;
    private readonly double ropeTheta;
    private readonly float epsilon;

    private sealed record Layer(
        float[] InputNorm,
        float[] PostAttentionNorm,
        float[] QueryNorm,
        float[] KeyNorm,
        ushort[] Query,
        ushort[] Key,
        ushort[] Value,
        ushort[] Output,
        ushort[] Gate,
        ushort[] Up,
        ushort[] Down);

    private Qwen3PartialModel(ModelSpec spec, SafetensorsReader reader, Layer[] layers, double ropeTheta, float epsilon)
    {
        this.spec = spec;
        this.reader = reader;
        this.layers = layers;
        this.ropeTheta = ropeTheta;
        this.epsilon = epsilon;
    }

    public ModelSpec Spec => spec;

    /// <summary>The settings this lab needs from config.json, checked against the supported checkpoint.</summary>
    public sealed record Config(double RopeTheta, double RmsNormEpsilon);

    /// <summary>Reads config.json and rejects any checkpoint other than the supported one (MODEL_FILES_INVALID, config).</summary>
    public static Config ReadConfig(string path, ModelSpec spec)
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
            return new Config(root.GetProperty("rope_theta").GetDouble(), root.GetProperty("rms_norm_eps").GetDouble());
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
    public static Qwen3PartialModel Load(SafetensorsReader reader, ModelSpec spec, Config config, CancellationToken cancellationToken)
    {
        int d = spec.HiddenSize, q = spec.AttentionHeads * spec.HeadDim, kv = spec.KeyValueHeads * spec.HeadDim, m = spec.IntermediateSize;
        var layers = new Layer[spec.LayersRun];
        for (var i = 0; i < spec.LayersRun; i++)
        {
            var prefix = $"model.layers.{i}.";
            ushort[] Read(string name, params long[] shape)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return reader.ReadBf16(prefix + name, shape);
            }

            layers[i] = new Layer(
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
        return new Qwen3PartialModel(spec, reader, layers, config.RopeTheta, (float)config.RmsNormEpsilon);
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

    /// <summary>
    /// Runs the layers on one sentence, alone (no padding, batch or cache), and returns every state of every position:
    /// states[0] holds the table rows, states[n] the output of layer n, each as positions × HiddenSize values. No final
    /// normalization is applied.
    /// </summary>
    public float[][] Run(IReadOnlyList<int> ids, int maxDegreeOfParallelism, CancellationToken cancellationToken)
    {
        int n = ids.Count, d = spec.HiddenSize, headDim = spec.HeadDim, heads = spec.AttentionHeads, kvHeads = spec.KeyValueHeads;
        var parallel = new ParallelOptions { MaxDegreeOfParallelism = maxDegreeOfParallelism, CancellationToken = cancellationToken };

        // State 0: the table row of each token.
        var x = new float[n * d];
        for (var t = 0; t < n; t++) ReadEmbeddingRow(reader, spec, ids[t]).CopyTo(x, t * d);
        var states = new float[spec.LayersRun + 1][];
        states[0] = (float[])x.Clone();

        var (cos, sin) = RotaryTables(n);
        foreach (var (layer, index) in layers.Select((layer, index) => (layer, index)))
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Attention: each position mixes in values from itself and the positions before it.
            var h = RmsNormRows(x, n, d, layer.InputNorm);
            var query = MatMul(h, n, d, layer.Query, heads * headDim, parallel);
            var key = MatMul(h, n, d, layer.Key, kvHeads * headDim, parallel);
            var value = MatMul(h, n, d, layer.Value, kvHeads * headDim, parallel);
            NormalizeHeads(query, n * heads, headDim, layer.QueryNorm);
            NormalizeHeads(key, n * kvHeads, headDim, layer.KeyNorm);
            ApplyRotary(query, n, heads, headDim, cos, sin);
            ApplyRotary(key, n, kvHeads, headDim, cos, sin);
            var context = CausalAttention(query, key, value, n, parallel);
            Add(x, MatMul(context, n, heads * headDim, layer.Output, d, parallel));

            // MLP: SiLU(gate) × up, then down.
            var h2 = RmsNormRows(x, n, d, layer.PostAttentionNorm);
            var gate = MatMul(h2, n, d, layer.Gate, spec.IntermediateSize, parallel);
            var up = MatMul(h2, n, d, layer.Up, spec.IntermediateSize, parallel);
            for (var i = 0; i < gate.Length; i++) gate[i] = gate[i] / (1 + MathF.Exp(-gate[i])) * up[i];
            Add(x, MatMul(gate, n, spec.IntermediateSize, layer.Down, d, parallel));

            states[index + 1] = (float[])x.Clone();
        }
        return states;
    }

    /// <summary>
    /// Scaled dot-product attention with grouped query heads. The causal mask is the loop bound: position i reads keys
    /// and values of positions 0 to i only, so a later token can never change an earlier position.
    /// </summary>
    private float[] CausalAttention(float[] query, float[] key, float[] value, int n, ParallelOptions parallel)
    {
        int heads = spec.AttentionHeads, kvHeads = spec.KeyValueHeads, headDim = spec.HeadDim, group = heads / kvHeads;
        var context = new float[n * heads * headDim];
        var scale = 1.0f / MathF.Sqrt(headDim);
        Parallel.For(0, heads, parallel, head =>
        {
            var kvHead = head / group; // several query heads share one key/value head
            var weights = new float[n];
            for (var i = 0; i < n; i++)
            {
                var q = query.AsSpan((i * heads + head) * headDim, headDim);
                var max = float.NegativeInfinity;
                for (var j = 0; j <= i; j++)
                {
                    weights[j] = Dot(q, key.AsSpan((j * kvHeads + kvHead) * headDim, headDim)) * scale;
                    if (weights[j] > max) max = weights[j];
                }
                var sum = 0f;
                for (var j = 0; j <= i; j++)
                {
                    weights[j] = MathF.Exp(weights[j] - max); // softmax, shifted by the maximum for stability
                    sum += weights[j];
                }
                var output = context.AsSpan((i * heads + head) * headDim, headDim);
                for (var j = 0; j <= i; j++)
                {
                    var w = weights[j] / sum;
                    var v = value.AsSpan((j * kvHeads + kvHead) * headDim, headDim);
                    for (var c = 0; c < headDim; c++) output[c] += w * v[c];
                }
            }
        });
        return context;
    }

    /// <summary>Rotary position embedding tables (rotate-half form): angle = position / theta^(2i / headDim).</summary>
    private (float[] Cos, float[] Sin) RotaryTables(int n)
    {
        int headDim = spec.HeadDim, half = headDim / 2;
        var cos = new float[n * headDim];
        var sin = new float[n * headDim];
        for (var p = 0; p < n; p++)
        {
            for (var i = 0; i < half; i++)
            {
                var inverseFrequency = 1.0 / Math.Pow(ropeTheta, 2.0 * i / headDim);
                var angle = p * inverseFrequency;
                cos[p * headDim + i] = cos[p * headDim + i + half] = (float)Math.Cos(angle);
                sin[p * headDim + i] = sin[p * headDim + i + half] = (float)Math.Sin(angle);
            }
        }
        return (cos, sin);
    }

    private static void ApplyRotary(float[] values, int n, int heads, int headDim, float[] cos, float[] sin)
    {
        var half = headDim / 2;
        var rotated = new float[headDim];
        for (var p = 0; p < n; p++)
        {
            for (var h = 0; h < heads; h++)
            {
                var offset = (p * heads + h) * headDim;
                for (var i = 0; i < headDim; i++)
                {
                    var other = i < half ? -values[offset + i + half] : values[offset + i - half];
                    rotated[i] = values[offset + i] * cos[p * headDim + i] + other * sin[p * headDim + i];
                }
                rotated.CopyTo(values, offset);
            }
        }
    }

    /// <summary>Root-mean-square normalization of each row, then a learned scale per value.</summary>
    private float[] RmsNormRows(float[] x, int rows, int width, float[] weight)
    {
        var y = new float[rows * width];
        for (var r = 0; r < rows; r++)
        {
            double squares = 0;
            for (var i = 0; i < width; i++) squares += (double)x[r * width + i] * x[r * width + i];
            var inverse = (float)(1.0 / Math.Sqrt(squares / width + epsilon));
            for (var i = 0; i < width; i++) y[r * width + i] = x[r * width + i] * inverse * weight[i];
        }
        return y;
    }

    private void NormalizeHeads(float[] values, int rows, int headDim, float[] weight) =>
        RmsNormRows(values, rows, headDim, weight).CopyTo(values, 0);

    /// <summary>
    /// y[n, outDim] = x[n, inDim] × W[outDim, inDim]ᵀ, in parallel over output features. Each BF16 weight row is
    /// widened once into a per-thread buffer and used for every position.
    /// </summary>
    private static float[] MatMul(float[] x, int n, int inDim, ushort[] weights, int outDim, ParallelOptions parallel)
    {
        var y = new float[n * outDim];
        Parallel.For(0, outDim, parallel, () => new float[inDim], (o, _, row) =>
        {
            Bf16.Widen(weights.AsSpan(o * inDim, inDim), row);
            for (var t = 0; t < n; t++) y[t * outDim + o] = Dot(x.AsSpan(t * inDim, inDim), row);
            return row;
        }, _ => { });
        return y;
    }

    private static void Add(float[] target, float[] values)
    {
        for (var i = 0; i < target.Length; i++) target[i] += values[i];
    }

    private static float Dot(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        var accumulator = Vector<float>.Zero;
        var width = Vector<float>.Count;
        var i = 0;
        for (; i <= a.Length - width; i += width) accumulator += new Vector<float>(a[i..]) * new Vector<float>(b[i..]);
        var sum = Vector.Sum(accumulator);
        for (; i < a.Length; i++) sum += a[i] * b[i];
        return sum;
    }
}
