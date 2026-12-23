using System.Text.Json;
using AiEngineeringLab.Api.Features.TextEmbeddings.Domain;

namespace AiEngineeringLab.Tests.Features.TextEmbeddings;

/// <summary>
/// The figures of the lab's introductory text show fixed, invented vectors stored in the frontend
/// (aboutExamples.json). They are not model outputs. These tests check them with the lab's own
/// CosineSimilarity, so a figure cannot say something the calculation would not.
/// </summary>
public sealed class TextEmbeddingsAboutExamplesTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record WordVector(string Id, float[] Vector);

    private sealed record AngleExample(int Degrees, float[] A, float[] B, double Similarity);

    private sealed record Examples(WordVector[] Vectors, AngleExample[] Angles);

    private static Examples Read()
    {
        var relativePath = Path.Combine("src", "frontend", "src", "features", "text-embeddings", "aboutExamples.json");
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, relativePath)))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return JsonSerializer.Deserialize<Examples>(File.ReadAllText(Path.Combine(directory.FullName, relativePath)), Json)!;
    }

    private static double Similarity(Examples examples, string first, string second) =>
        CosineSimilarity.Calculate(
            examples.Vectors.Single(word => word.Id == first).Vector,
            examples.Vectors.Single(word => word.Id == second).Vector);

    [Fact]
    public void Figures_ShowTheFourWordsInOrder() =>
        Assert.Equal(["dog", "hound", "cat", "computer"], Read().Vectors.Select(word => word.Id));

    [Fact]
    public void Figures_UseTwoDimensions() => Assert.All(Read().Vectors, word => Assert.Equal(2, word.Vector.Length));

    [Fact]
    public void RelativeToDog_HoundIsClosestThenCatThenComputer()
    {
        var examples = Read();

        var hound = Similarity(examples, "dog", "hound");
        var cat = Similarity(examples, "dog", "cat");
        var computer = Similarity(examples, "dog", "computer");

        Assert.True(hound > cat && cat > computer, $"hound {hound}, cat {cat}, computer {computer}");
        // The values written in the specification for reviewers.
        Assert.Equal(0.9996, hound, 0.0001);
        Assert.Equal(0.96, cat, 0.0001);
        Assert.Equal(0.39, computer, 0.01);
    }

    [Fact]
    public void EveryAnimalComputerPair_IsPositiveAndBelowEveryAnimalPair()
    {
        // The figure must not suggest that unrelated words get negative values.
        var examples = Read();
        string[] animals = ["dog", "hound", "cat"];
        var animalPairs = animals.SelectMany((first, i) => animals.Skip(i + 1).Select(second => Similarity(examples, first, second))).ToList();
        var computerPairs = animals.Select(animal => Similarity(examples, animal, "computer")).ToList();

        Assert.All(computerPairs, value => Assert.True(value is > 0 and <= 1, $"{value} is not positive"));
        Assert.True(computerPairs.Max() < animalPairs.Min(), $"computer {computerPairs.Max()}, animals {animalPairs.Min()}");
    }

    [Theory]
    [InlineData(15, 0.97)]
    [InlineData(90, 0.00)]
    [InlineData(180, -1.00)]
    public void AngleFigure_MatchesTheCalculation(int degrees, double shownValue)
    {
        var example = Read().Angles.Single(angle => angle.Degrees == degrees);
        var radians = degrees * Math.PI / 180;

        // The stored B is (cos θ, sin θ), with six decimal places.
        Assert.Equal([1f, 0f], example.A);
        Assert.Equal(Math.Cos(radians), example.B[0], 1e-6);
        Assert.Equal(Math.Sin(radians), example.B[1], 1e-6);

        var calculated = CosineSimilarity.Calculate(example.A, example.B);
        Assert.Equal(calculated, example.Similarity, 1e-6);
        Assert.Equal(shownValue, Math.Round(example.Similarity, 2), 1e-12);
    }
}
