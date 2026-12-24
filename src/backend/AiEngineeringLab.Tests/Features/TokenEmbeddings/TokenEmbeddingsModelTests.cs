using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;
using AiEngineeringLab.Api.Features.TokenEmbeddings.Infrastructure.Files;
using static AiEngineeringLab.Tests.Features.TokenEmbeddings.TokenEmbeddingsFixtures;

namespace AiEngineeringLab.Tests.Features.TokenEmbeddings;

/// <summary>
/// The lab's calculation on the tiny random Qwen3 checkpoint, against the hidden states PyTorch/transformers produced
/// for the same weights (tiny-reference.json). The tiny model means nothing; it checks the arithmetic and the causal
/// rule of the code, which is the same code that runs the real model.
/// </summary>
public sealed class TokenEmbeddingsModelTests
{
    // Tolerances on each position's vector: relative to its largest absolute value, plus an absolute floor.
    private const double RelativeTolerance = 1e-5;
    private const double AbsoluteTolerance = 1e-5;

    private static readonly Lazy<(Qwen3PartialModel Model, SafetensorsReader Reader)> Tiny = new(() =>
    {
        var spec = TinySpec;
        var reader = SafetensorsReader.Open(Path.Combine(TinyFolder, "model.safetensors"));
        var config = Qwen3ModelLoader.ReadConfig(Path.Combine(TinyFolder, "config.json"), spec);
        return (Qwen3ModelLoader.Load(reader, spec, config, CancellationToken.None), reader);
    });

    private static Qwen3PartialModel Model => Tiny.Value.Model;

    public static TheoryData<string> SequenceNames() => new(["base", "changed-suffix", "changed-prefix", "repeated", "single"]);

    private static (int[] Ids, float[][][] States) Reference(string name)
    {
        using var document = ReadJson(Folder("tiny-reference.json"));
        var sequence = document.RootElement.GetProperty("sequences").GetProperty(name);
        int[] ids = [.. sequence.GetProperty("ids").EnumerateArray().Select(id => id.GetInt32())];
        float[][][] states = [.. sequence.GetProperty("states").EnumerateArray().Select(state =>
            state.EnumerateArray().Select(position => position.EnumerateArray().Select(value => value.GetSingle()).ToArray()).ToArray())];
        return (ids, states);
    }

    [Theory]
    [MemberData(nameof(SequenceNames))]
    public void Run_MatchesThePyTorchReference_AtEveryPositionAndState(string name)
    {
        var (ids, expected) = Reference(name);
        var states = Model.Run(ids, maxDegreeOfParallelism: 2, CancellationToken.None);
        var d = TinySpec.HiddenSize;

        Assert.Equal(TinySpec.LayersRun + 1, states.Length);
        Assert.Equal(expected.Length, states.Length);
        for (var s = 0; s < states.Length; s++)
        {
            for (var p = 0; p < ids.Length; p++)
            {
                var reference = expected[s][p];
                var actual = states[s].AsSpan(p * d, d);
                var scale = reference.Max(value => Math.Abs((double)value));
                var maxDifference = VectorComparison.Compare(actual, reference).MaxAbsDifference;
                Assert.True(
                    maxDifference <= RelativeTolerance * scale + AbsoluteTolerance,
                    $"{name}: state {s}, position {p}: max |diff| {maxDifference:E2} with max |reference| {scale:E2}");
            }
        }
    }

    [Fact]
    public void TableRow_IsExactlyTheSameRow_ForTheSameIdAtAnyPosition()
    {
        var states = Model.Run([42, 42, 42, 42], 2, CancellationToken.None);
        var d = TinySpec.HiddenSize;

        for (var p = 1; p < 4; p++) Assert.True(VectorComparison.Compare(states[0].AsSpan(0, d), states[0].AsSpan(p * d, d)).ExactlyIdentical);
        // After the layers, the same ID at another position differs (position and earlier tokens).
        Assert.False(VectorComparison.Compare(states[1].AsSpan(0, d), states[1].AsSpan(3 * d, d)).ExactlyIdentical);
    }

    [Fact]
    public void ChangingOnlyLaterTokens_LeavesEveryStateOfEarlierPositionsExactlyIdentical()
    {
        var baseStates = Model.Run([5, 17, 99, 300, 42, 7], 2, CancellationToken.None);
        var changed = Model.Run([5, 17, 99, 300, 11, 480], 2, CancellationToken.None);
        var d = TinySpec.HiddenSize;

        for (var s = 0; s < baseStates.Length; s++)
        {
            for (var p = 0; p <= 3; p++)
            {
                Assert.True(VectorComparison.Compare(baseStates[s].AsSpan(p * d, d), changed[s].AsSpan(p * d, d)).ExactlyIdentical, $"state {s}, position {p}");
            }
            if (s > 0) Assert.False(VectorComparison.Compare(baseStates[s].AsSpan(4 * d, d), changed[s].AsSpan(4 * d, d)).ExactlyIdentical);
        }
    }

    [Fact]
    public void ChangingAnEarlierToken_ChangesTheLayersButNotTheTableRow()
    {
        var baseStates = Model.Run([5, 17, 99, 300], 2, CancellationToken.None);
        var changed = Model.Run([6, 17, 99, 300], 2, CancellationToken.None);
        var d = TinySpec.HiddenSize;

        Assert.True(VectorComparison.Compare(baseStates[0].AsSpan(3 * d, d), changed[0].AsSpan(3 * d, d)).ExactlyIdentical);
        for (var s = 1; s < baseStates.Length; s++)
            Assert.False(VectorComparison.Compare(baseStates[s].AsSpan(3 * d, d), changed[s].AsSpan(3 * d, d)).ExactlyIdentical, $"state {s}");
    }

    [Fact]
    public void Run_GivesExactlyTheSameResult_WhenRepeated_AndWithOtherParallelism()
    {
        int[] ids = [5, 17, 99, 300, 42, 7];
        var first = Model.Run(ids, 1, CancellationToken.None);
        var second = Model.Run(ids, 4, CancellationToken.None);

        for (var s = 0; s < first.Length; s++) Assert.True(VectorComparison.Compare(first[s], second[s]).ExactlyIdentical);
    }

    [Fact]
    public void Run_StopsWhenCancelled()
    {
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => Model.Run([5, 17, 99], 2, cancelled.Token));
    }

    [Fact]
    public void Load_StopsWhenCancelled_AndChecksEveryTensorShape()
    {
        using var reader = SafetensorsReader.Open(Path.Combine(TinyFolder, "model.safetensors"));
        var config = Qwen3ModelLoader.ReadConfig(Path.Combine(TinyFolder, "config.json"), TinySpec);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => Qwen3ModelLoader.Load(reader, TinySpec, config, cancelled.Token));
        var wrongShape = TinySpec with { IntermediateSize = 64 };
        Assert.Equal("shape", Assert.Throws<ModelFilesException>(() => Qwen3ModelLoader.Load(reader, wrongShape, config, CancellationToken.None)).Reason);
    }
}
