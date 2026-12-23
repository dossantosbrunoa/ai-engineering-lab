using System.Text.Json;
using AiEngineeringLab.Api.Features.LanguageModelInference.Application;
using AiEngineeringLab.Api.Features.LanguageModelInference.Domain;
using AiEngineeringLab.Api.Features.LanguageModelInference.Endpoints;
using AiEngineeringLab.Api.Features.LanguageModelInference.Infrastructure.Ollama;
using static AiEngineeringLab.Tests.Features.TokenEmbeddings.TokenEmbeddingsFixtures;

namespace AiEngineeringLab.Tests.Features.LanguageModelInference;

/// <summary>
/// The figures of the About text show fixed examples (aboutExamples.json): the first steps of real greedy runs of this
/// lab, recorded on 2026-12-16. These tests check every probability and "Other tokens" value the figures display with
/// the lab's own <see cref="InferenceTraceMapper"/>, so the figures cannot say something the lab would not.
/// </summary>
public sealed class LanguageModelInferenceAboutExamplesTests
{
    private static JsonElement Examples()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src", "frontend")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        var path = Path.Combine(directory!.FullName, "src", "frontend", "src", "features", "language-model-inference", "aboutExamples.json");
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement.Clone();
    }

    private static OllamaTokenLogprob Entry(JsonElement item, JsonElement[]? candidates = null) => new(
        item.GetProperty("text").GetString(),
        item.GetProperty("logProbability").GetDouble(),
        null,
        candidates?.Select(candidate => Entry(candidate)).ToArray());

    [Theory]
    [InlineData("en-US")]
    [InlineData("pt-BR")]
    public void FigureValues_AreTheLabsOwnCalculation(string language)
    {
        var example = Examples().GetProperty(language);
        var steps = example.GetProperty("steps").EnumerateArray().ToArray();
        var answer = new OllamaGenerateResponse(
            "qwen3:4b",
            string.Concat(steps.Select(step => step.GetProperty("text").GetString())),
            Done: true,
            DoneReason: "length",
            EvalCount: steps.Length,
            PromptEvalCount: null,
            TotalDuration: null,
            LoadDuration: null,
            steps.Select(step => Entry(step, step.GetProperty("candidates").EnumerateArray().ToArray())).ToArray());
        var input = new InferenceInput(example.GetProperty("text").GetString()!, InferenceSelections.Greedy, null, null, steps.Length);

        var mapped = InferenceTraceMapper.Map(
            input, InferenceSettingsPolicy.Effective(input), new InferenceModel("qwen3:4b", null, "", false), answer)!;

        Assert.Equal(steps.Length, mapped.Steps.Count);
        for (var i = 0; i < steps.Length; i++)
        {
            var shown = steps[i];
            var step = mapped.Steps[i];
            Assert.Empty(step.Warnings);
            Assert.Equal(shown.GetProperty("probability").GetDouble(), step.Probability, 12);
            Assert.Equal(shown.GetProperty("otherProbability").GetDouble(), step.OtherProbability!.Value, 12);
            var candidates = shown.GetProperty("candidates").EnumerateArray().ToArray();
            for (var c = 0; c < candidates.Length; c++)
            {
                Assert.Equal(candidates[c].GetProperty("probability").GetDouble(), step.Candidates[c].Probability, 12);
            }

            // Greedy selection: the chosen piece is the first, most likely candidate (the figure's arrow).
            Assert.Equal(0, step.SelectedRank);
            Assert.Equal(step.Candidates.Max(candidate => candidate.Probability), step.Candidates[0].Probability);
        }

        // The illustrative draw of the sampling figure lands on a less likely candidate that is in the list.
        var sampled = example.GetProperty("sampledCandidate").GetInt32();
        Assert.InRange(sampled, 1, steps[0].GetProperty("candidates").GetArrayLength() - 1);
    }

    // The Qwen3 tokenizer committed for LAB-007 (Fixtures/TokenEmbeddings/qwen3-tokenizer) is read here too; its README
    // lists this second use, so a change to those files also has to keep these figure tests passing.
    private static string[] TokenValues(string text) => Tokenizer.Encode(text).Tokens.Select(token => token.Value!).ToArray();

    /// <summary>
    /// The inference-path figure is an illustrative question and answer: its vectors, logits and probabilities are made
    /// up. What it shows as real must still be real, and its made-up numbers must follow the arithmetic the text
    /// describes. The tokens and IDs come from the Qwen3 tokenizer committed for LAB-007, whose vocabulary and merges
    /// are those of the qwen3:4b model (see the LAB-008 specification, "Figures").
    /// </summary>
    [Theory]
    [InlineData("en-US")]
    [InlineData("pt-BR")]
    public void InferencePathFigure_ShowsRealTokensAndConsistentMadeUpNumbers(string language)
    {
        var path = Examples().GetProperty(language).GetProperty("path");

        // 1. The question's tokens and IDs are exactly those of the tokenizer.
        var question = path.GetProperty("question").GetString()!;
        var tokens = path.GetProperty("tokens").EnumerateArray().ToArray();
        var encoded = Tokenizer.Encode(question).Tokens;
        Assert.Equal(encoded.Select(token => token.Value), tokens.Select(token => token.GetProperty("text").GetString()));
        Assert.Equal(encoded.Select(token => token.Id), tokens.Select(token => token.GetProperty("id").GetInt32()));

        // 2. Every made-up vector shows the same number of values, and the same ID reads the same table row.
        var sizes = tokens.SelectMany(token => new[] { token.GetProperty("embeddingRow"), token.GetProperty("lastLayer") })
            .Select(vector => vector.GetArrayLength()).Distinct().ToArray();
        Assert.Single(sizes);
        Assert.Equal(3, sizes[0]); // The figure says "only 3 are shown" (figures.path.illustrative).
        foreach (var sameId in tokens.GroupBy(token => token.GetProperty("id").GetInt32()))
            Assert.Single(sameId.Select(token => string.Join(",", token.GetProperty("embeddingRow").EnumerateArray().Select(value => value.GetDouble()))).Distinct());

        // 3. Probability = exp(logit − logSumExp) (softmax with a made-up total), "All the other tokens" is the rest,
        // each candidate is one token, and the candidates are in decreasing order.
        var logSumExp = path.GetProperty("logSumExp").GetDouble();
        var candidates = path.GetProperty("candidates").EnumerateArray().ToArray();
        foreach (var candidate in candidates)
        {
            Assert.Equal(Math.Exp(candidate.GetProperty("logit").GetDouble() - logSumExp), candidate.GetProperty("probability").GetDouble(), 12);
            Assert.Single(TokenValues(candidate.GetProperty("text").GetString()!));
        }

        var probabilities = candidates.Select(candidate => candidate.GetProperty("probability").GetDouble()).ToArray();
        Assert.Equal(probabilities.OrderDescending(), probabilities);
        Assert.Equal(1 - probabilities.Sum(), path.GetProperty("otherProbability").GetDouble(), 12);
        Assert.True(path.GetProperty("otherProbability").GetDouble() > 0);

        // 4. The first answer step is the most likely candidate, with its probability; the answer's tokens, then the end
        // token (null), make up the answer exactly as the tokenizer splits it.
        var answerSteps = path.GetProperty("answerSteps").EnumerateArray().ToArray();
        Assert.Equal(candidates[0].GetProperty("text").GetString(), answerSteps[0].GetProperty("text").GetString());
        Assert.Equal(probabilities[0], answerSteps[0].GetProperty("probability").GetDouble(), 12);
        Assert.Equal(JsonValueKind.Null, answerSteps[^1].GetProperty("text").ValueKind);
        var answerTokens = answerSteps[..^1].Select(step => step.GetProperty("text").GetString()!).ToArray();
        Assert.Equal(TokenValues(path.GetProperty("answer").GetString()!), answerTokens);
        foreach (var step in answerSteps)
            Assert.InRange(step.GetProperty("probability").GetDouble(), double.Epsilon, 1);
    }
}
