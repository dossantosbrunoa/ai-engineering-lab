using System.Text.Json;
using AiEngineeringLab.Api.Features.Vectorization.Application;
using AiEngineeringLab.Api.Features.Vectorization.Domain;
using AiEngineeringLab.Api.Features.Vectorization.Endpoints;

namespace AiEngineeringLab.Tests.Features.Vectorization;

/// <summary>
/// The figures in the lab's introductory text show fixed examples stored in the frontend (aboutExamples.json).
/// These tests run the real algorithm on every example, so a figure cannot show something that the lab
/// would not calculate.
/// </summary>
public sealed class VectorizationAboutExamplesTests
{
    private const double Tolerance = 1e-10;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record Example(string[][] Terms, VectorizationRequest Request, VectorizationResponse Response);

    private static Dictionary<string, Dictionary<string, Example>> ReadExamples()
    {
        var relativePath = Path.Combine("src", "frontend", "src", "features", "vectorization", "aboutExamples.json");
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, relativePath)))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, Example>>>(
            File.ReadAllText(Path.Combine(directory.FullName, relativePath)), Json)!;
    }

    private static void AssertClose(IReadOnlyList<double> expected, IReadOnlyList<double> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            Assert.Equal(expected[i], actual[i], Tolerance);
        }
    }

    [Fact]
    public void Examples_CoverEveryStrategyInBothLanguages()
    {
        var examples = ReadExamples();

        Assert.Equal(["en-US", "pt-BR"], examples.Keys.Order(StringComparer.Ordinal));
        Assert.All(examples.Values, strategies => Assert.Equal(VectorizationStrategies.All, strategies.Keys));
    }

    [Theory]
    [InlineData("en-US", "cat chases dog", "dog chases cat", "cat sees cat")]
    [InlineData("pt-BR", "gato persegue cachorro", "cachorro persegue gato", "gato vê gato")]
    public void Examples_MatchTheRealAlgorithm(string language, params string[] documents)
    {
        foreach (var (strategy, (terms, request, response)) in ReadExamples()[language])
        {
            // Every figure uses the same documents, and the N-grams figure uses size 2.
            Assert.Equal(strategy, request.Strategy);
            Assert.Equal(strategy == VectorizationStrategies.Ngrams ? 2 : null, request.NgramSize);
            Assert.Equal(documents, request.Documents!);

            // The terms of each document, in order. The API does not return them.
            Assert.Equal(
                documents.Select(text => TextVectorizer.BuildTerms(TextVectorizer.ExtractWords(text), request.NgramSize ?? 1)),
                terms);

            var outcome = VectorizationRunner.Run(request);
            Assert.True(outcome.IsValid, string.Join(", ", outcome.Errors.Select(error => error.Code)));
            var actual = outcome.Response!;

            Assert.Equal(actual.Strategy, response.Strategy);
            Assert.Equal(actual.NgramSize, response.NgramSize);
            Assert.Equal(actual.Vocabulary, response.Vocabulary);
            Assert.Equal(actual.Metrics, response.Metrics);
            Assert.Equal(actual.TermCounts, response.TermCounts);
            Assert.Equal(actual.DocumentFrequencies, response.DocumentFrequencies);

            Assert.Equal(actual.Vectors.Count, response.Vectors.Count);
            for (var document = 0; document < actual.Vectors.Count; document++)
            {
                AssertClose(actual.Vectors[document], response.Vectors[document]);
            }

            Assert.Equal(strategy == VectorizationStrategies.Tfidf, response.InverseDocumentFrequencies is not null);
            if (actual.InverseDocumentFrequencies is { } idf)
            {
                AssertClose(idf, response.InverseDocumentFrequencies!);
            }
        }
    }
}
