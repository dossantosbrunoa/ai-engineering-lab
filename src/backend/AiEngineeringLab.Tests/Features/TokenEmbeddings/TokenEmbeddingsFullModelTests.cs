using System.Runtime.InteropServices;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files;
using Xunit.Abstractions;
using static AiEngineeringLab.Tests.Features.TokenEmbeddings.TokenEmbeddingsFixtures;

namespace AiEngineeringLab.Tests.Features.TokenEmbeddings;

/// <summary>
/// Skipped unless AI_LAB_QWEN3_MODEL_DIR points to the folder downloaded by models/qwen3-0.6b-base/prepare_model.mjs.
/// Local only, never in CI (ADR-010).
/// </summary>
public sealed class Qwen3ModelFactAttribute : FactAttribute
{
    public const string Variable = "AI_LAB_QWEN3_MODEL_DIR";

    public Qwen3ModelFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"Set {Variable} to the downloaded Qwen3-0.6B-Base folder to run this test.";
        }
    }
}

/// <summary>
/// Opt-in checks on the real model: the lab's calculation against hidden states that PyTorch/transformers produced for
/// the pinned revision (full-reference.bin), the causal checks and a close-ID pair. Results are printed, so they can be
/// recorded in the LAB-007 specification.
/// </summary>
public sealed class TokenEmbeddingsFullModelTests(ITestOutputHelper output)
{
    // Per position: max |diff| ≤ relative × max |reference value| + absolute floor. Not bitwise: the summation order of
    // the C# code differs from PyTorch's, and results may differ slightly between CPUs.
    private const double RelativeTolerance = 1e-5;
    private const double AbsoluteTolerance = 1e-4;

    private static readonly Lazy<(Qwen3PartialModel Model, QwenTokenizer Tokenizer)> Real = new(() =>
    {
        var directory = Environment.GetEnvironmentVariable(Qwen3ModelFactAttribute.Variable)!;
        var spec = ModelSpec.Qwen3_0_6B_Base;
        var reader = SafetensorsReader.Open(Path.Combine(directory, "model.safetensors"));
        var config = Qwen3ModelLoader.ReadConfig(Path.Combine(directory, "config.json"), spec);
        return (Qwen3ModelLoader.Load(reader, spec, config, CancellationToken.None), QwenTokenizerLoader.Load(directory));
    });

    private static int[] Ids(string text) => [.. Real.Value.Tokenizer.Encode(text).Tokens.Select(token => token.Id)];

    [Qwen3ModelFact]
    public void RealTokenizerFiles_GiveTheGoldenIds()
    {
        foreach (var row in TokenEmbeddingsTokenizerTests.GoldenCases())
        {
            Assert.Equal((int[])row[1], Ids((string)row[0]));
        }
    }

    [Qwen3ModelFact]
    public void Run_MatchesTheReferenceImplementation_AtEveryPositionAndState()
    {
        using var index = ReadJson(Folder("full-reference.json"));
        var floats = MemoryMarshal.Cast<byte, float>(File.ReadAllBytes(Folder("full-reference.bin"))).ToArray();
        var d = index.RootElement.GetProperty("hiddenSize").GetInt32();
        var stateCount = index.RootElement.GetProperty("states").GetInt32();
        double worstRelative = 0, worstAbsolute = 0;
        var positions = 0;

        foreach (var item in index.RootElement.GetProperty("cases").EnumerateArray())
        {
            var text = item.GetProperty("text").GetString()!;
            int[] ids = [.. item.GetProperty("ids").EnumerateArray().Select(id => id.GetInt32())];
            Assert.Equal(ids, Ids(text));
            var offset = item.GetProperty("offset").GetInt32();
            var states = Real.Value.Model.Run(ids, 2, CancellationToken.None);
            Assert.Equal(stateCount, states.Length);

            for (var s = 0; s < stateCount; s++)
            {
                for (var p = 0; p < ids.Length; p++)
                {
                    var reference = floats.AsSpan(offset + (s * ids.Length + p) * d, d);
                    var actual = states[s].AsSpan(p * d, d);
                    var scale = 0.0;
                    foreach (var value in reference) scale = Math.Max(scale, Math.Abs(value));
                    var difference = VectorComparison.Compare(actual, reference).MaxAbsDifference;
                    worstAbsolute = Math.Max(worstAbsolute, difference);
                    worstRelative = Math.Max(worstRelative, difference / scale);
                    Assert.True(difference <= RelativeTolerance * scale + AbsoluteTolerance,
                        $"\"{text}\": state {s}, position {p}: max |diff| {difference:E2}, max |reference| {scale:E2}");
                }
            }
            positions += ids.Length;
        }
        output.WriteLine($"Compared {positions} positions × {stateCount} states. Worst max|diff|/max|reference| {worstRelative:E2}; worst max|diff| {worstAbsolute:E2}.");
    }

    [Qwen3ModelFact]
    public void CausalChecks_HoldOnTheRealModel()
    {
        var d = ModelSpec.Qwen3_0_6B_Base.HiddenSize;
        var model = Real.Value.Model;

        // Same prefix, different suffix: " bank" (position 5) exactly identical in every state.
        var today = Ids("The client walked to the bank today.");
        var yesterday = Ids("The client walked to the bank yesterday.");
        Assert.Equal(today[..6], yesterday[..6]);
        var a = model.Run(today, 2, CancellationToken.None);
        var b = model.Run(yesterday, 2, CancellationToken.None);
        for (var s = 0; s < a.Length; s++) Assert.True(VectorComparison.Compare(a[s].AsSpan(5 * d, d), b[s].AsSpan(5 * d, d)).ExactlyIdentical, $"state {s}");

        // Different prefix: the table row is identical, at least one layer differs.
        var river = model.Run(Ids("The river bank"), 2, CancellationToken.None);
        var savings = model.Run(Ids("The savings bank"), 2, CancellationToken.None);
        Assert.True(VectorComparison.Compare(river[0].AsSpan(2 * d, d), savings[0].AsSpan(2 * d, d)).ExactlyIdentical);
        Assert.Contains(Enumerable.Range(1, river.Length - 1), s => !VectorComparison.Compare(river[s].AsSpan(2 * d, d), savings[s].AsSpan(2 * d, d)).ExactlyIdentical);
        for (var s = 0; s < river.Length; s++)
            output.WriteLine($"state {s}: cosine {VectorComparison.Compare(river[s].AsSpan(2 * d, d), savings[s].AsSpan(2 * d, d)).Cosine:F6}");
    }

    [Qwen3ModelFact]
    public void CloseIds_HaveDifferentRows()
    {
        // Chosen from the tokenizer before any vector was looked at: " bank" (6073) and the next ID, 6074.
        var directory = Environment.GetEnvironmentVariable(Qwen3ModelFactAttribute.Variable)!;
        using var reader = SafetensorsReader.Open(Path.Combine(directory, "model.safetensors"));
        var spec = ModelSpec.Qwen3_0_6B_Base;

        var comparison = VectorComparison.Compare(
            Qwen3ModelLoader.ReadEmbeddingRow(reader, spec, 6073),
            Qwen3ModelLoader.ReadEmbeddingRow(reader, spec, 6074));

        Assert.False(comparison.ExactlyIdentical);
        output.WriteLine($"IDs 6073 and 6074 ({Real.Value.Tokenizer.Decode([6074])}): cosine {comparison.Cosine:F6}");
    }
}
