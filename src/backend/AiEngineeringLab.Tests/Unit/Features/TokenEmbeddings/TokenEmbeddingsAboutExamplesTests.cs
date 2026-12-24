using AiEngineeringLab.Api.Features.TokenEmbeddings.Domain;
using static AiEngineeringLab.Tests.TestSupport.Features.TokenEmbeddings.TokenEmbeddingsFixtures;

namespace AiEngineeringLab.Tests.Unit.Features.TokenEmbeddings;

/// <summary>
/// The figure in the introductory text and the default sentences come from the frontend's aboutExamples.json. These
/// tests tokenize the sentences with the lab's own tokenizer, so the figure cannot show an ID or position the lab would
/// not produce.
/// </summary>
public sealed class TokenEmbeddingsAboutExamplesTests
{
    public static TheoryData<string> Locales() => new(["en-US", "pt-BR"]);

    [Theory]
    [MemberData(nameof(Locales))]
    public void FigureAndDefaults_ShowTheIdsAndPositionsOfTheLabsTokenizer(string locale)
    {
        using var document = ReadJson(RepositoryFiles.PathTo("src", "frontend", "src", "features", "token-embeddings", "aboutExamples.json"));
        var example = document.RootElement.GetProperty("examples").GetProperty(locale);
        var id = example.GetProperty("id").GetInt32();
        var position = example.GetProperty("position").GetInt32();
        var token = example.GetProperty("token").GetString();

        foreach (var sentence in example.GetProperty("sentences").EnumerateArray().Select(item => item.GetString()!))
        {
            var tokens = Tokenizer.Encode(sentence).Tokens;
            Assert.Equal(id, tokens[position].Id);
            Assert.Equal(token, tokens[position].Value);
            Assert.True(position >= 1, "Run layers needs a position after 0");
            Assert.True(tokens.Count <= SentenceTokens.MaxTokens);
        }
    }

    [Theory]
    [MemberData(nameof(Locales))]
    public void FigureTokens_AreTheTokensOfTheLabsTokenizer(string locale)
    {
        using var document = ReadJson(RepositoryFiles.PathTo("src", "frontend", "src", "features", "token-embeddings", "aboutExamples.json"));
        var example = document.RootElement.GetProperty("examples").GetProperty(locale);
        var position = example.GetProperty("position").GetInt32();
        var sentences = example.GetProperty("sentences").EnumerateArray().Select(item => item.GetString()!).ToArray();
        var figureTokens = example.GetProperty("tokens").EnumerateArray().Select(Strings).ToArray();

        // The first figure shows every token of both sentences, so they must be exactly the lab's tokens.
        Assert.Equal(sentences.Length, figureTokens.Length);
        for (var i = 0; i < sentences.Length; i++)
            Assert.Equal(Values(sentences[i]), figureTokens[i]);

        // The attention figure shows the second sentence followed by more text: the same tokens up to the target, then
        // at least one token after it, so the figure can show tokens that come later.
        var attention = example.GetProperty("attention");
        var attentionTokens = Strings(attention.GetProperty("tokens"));
        Assert.Equal(Values(string.Concat(attentionTokens)), attentionTokens);
        Assert.Equal(figureTokens[1], attentionTokens.Take(position + 1));
        Assert.True(attentionTokens.Length > position + 1, "The attention figure needs a token after the target");
        foreach (var index in attention.GetProperty("highlight").EnumerateArray().Select(item => item.GetInt32()))
            Assert.InRange(index, 0, position - 1);
    }

    [Theory]
    [MemberData(nameof(Locales))]
    public void Experiments_HaveThePositionsAndIdsTheirKindNeeds(string locale)
    {
        // The Experiment card offers these sentence pairs with their tokens preselected. Each kind shows one thing, and
        // that holds only if the lab's tokenizer gives the IDs and positions checked here.
        using var document = ReadJson(RepositoryFiles.PathTo("src", "frontend", "src", "features", "token-embeddings", "aboutExamples.json"));
        var example = document.RootElement.GetProperty("examples").GetProperty(locale);
        var experiments = example.GetProperty("experiments").EnumerateArray().ToArray();
        Assert.Equal(["prefix", "suffix", "position", "different"], experiments.Select(item => item.GetProperty("key").GetString()));

        // The first one is the default pair, the same as the figure.
        Assert.Equal(Strings(example.GetProperty("sentences")), Strings(experiments[0].GetProperty("sentences")));
        Assert.Equal([example.GetProperty("position").GetInt32(), example.GetProperty("position").GetInt32()],
            experiments[0].GetProperty("positions").EnumerateArray().Select(item => item.GetInt32()));

        foreach (var experiment in experiments)
        {
            var key = experiment.GetProperty("key").GetString();
            var sentences = Strings(experiment.GetProperty("sentences"));
            var positions = experiment.GetProperty("positions").EnumerateArray().Select(item => item.GetInt32()).ToArray();
            var a = Tokenizer.Encode(sentences[0]).Tokens;
            var b = Tokenizer.Encode(sentences[1]).Tokens;
            Assert.True(a.Count <= SentenceTokens.MaxTokens && b.Count <= SentenceTokens.MaxTokens);
            Assert.InRange(positions[0], 1, a.Count - 1);
            Assert.InRange(positions[1], 1, b.Count - 1);
            var (tokenA, tokenB) = (a[positions[0]], b[positions[1]]);
            Assert.NotNull(tokenA.Value);
            Assert.NotNull(tokenB.Value);

            switch (key)
            {
                case "prefix":
                    // Same token at the same position, different text before it.
                    Assert.Equal(tokenA.Id, tokenB.Id);
                    Assert.Equal(positions[0], positions[1]);
                    Assert.NotEqual(a.Take(positions[0]).Select(t => t.Id), b.Take(positions[1]).Select(t => t.Id));
                    break;
                case "suffix":
                    // The same tokens up to and including the target, different ones after it: every state stays identical.
                    Assert.Equal(positions[0], positions[1]);
                    Assert.Equal(a.Take(positions[0] + 1).Select(t => t.Id), b.Take(positions[1] + 1).Select(t => t.Id));
                    Assert.NotEqual(a.Select(t => t.Id), b.Select(t => t.Id));
                    break;
                case "position":
                    Assert.Equal(tokenA.Id, tokenB.Id);
                    Assert.NotEqual(positions[0], positions[1]);
                    break;
                case "different":
                    // Different tokens: only the table rows can be compared, and the page says why the layers do not run.
                    Assert.NotEqual(tokenA.Id, tokenB.Id);
                    break;
            }
        }
    }

    [Theory]
    [MemberData(nameof(Locales))]
    public void AttentionWeights_AreOnePerEarlierTokenAndFavorTheHighlightedOnes(string locale)
    {
        // The weights are illustrative (the lab does not measure attention), but they must fit the figure: one per token
        // up to the target, adding up to 1, and the tokens the text names get more than the other earlier tokens.
        using var document = ReadJson(RepositoryFiles.PathTo("src", "frontend", "src", "features", "token-embeddings", "aboutExamples.json"));
        var example = document.RootElement.GetProperty("examples").GetProperty(locale);
        var position = example.GetProperty("position").GetInt32();
        var attention = example.GetProperty("attention");
        var weights = attention.GetProperty("weights").EnumerateArray().Select(item => item.GetDouble()).ToArray();
        var highlight = attention.GetProperty("highlight").EnumerateArray().Select(item => item.GetInt32()).ToHashSet();

        Assert.Equal(position + 1, weights.Length);
        Assert.Equal(1.0, weights.Sum(), 9);
        Assert.All(weights, weight => Assert.InRange(weight, 0.0, 1.0));
        var others = Enumerable.Range(0, position).Where(index => !highlight.Contains(index)).Select(index => weights[index]).ToArray();
        foreach (var index in highlight) Assert.All(others, other => Assert.True(weights[index] > other));
    }

    [Fact]
    public void FigureLastRow_IsTheLastIdTheTokenizerCanProduce()
    {
        // The figure's table ends at the last valid ID (the last added token). The rows after it, up to vocab_size − 1,
        // are padding that the tokenizer never produces; the figure leaves them out as a simplification.
        using var document = ReadJson(RepositoryFiles.PathTo("src", "frontend", "src", "features", "token-embeddings", "aboutExamples.json"));
        using var tokenizerConfig = ReadJson(Path.Combine(TokenizerFolder, "tokenizer_config.json"));
        using var config = ReadJson(Path.Combine(TokenizerFolder, "config.json"));
        var lastAdded = tokenizerConfig.RootElement.GetProperty("added_tokens_decoder").EnumerateObject().Max(item => int.Parse(item.Name, System.Globalization.CultureInfo.InvariantCulture));
        var lastId = document.RootElement.GetProperty("lastId").GetInt32();

        Assert.Equal(lastAdded, lastId);
        Assert.True(lastId < config.RootElement.GetProperty("vocab_size").GetInt32());
        Assert.Equal(lastId, Tokenizer.Encode("<|im_end|><|endoftext|></think>").Tokens.Max(token => token.Id));
    }

    private static string[] Strings(System.Text.Json.JsonElement array) => array.EnumerateArray().Select(item => item.GetString()!).ToArray();

    private static string[] Values(string text) => Tokenizer.Encode(text).Tokens.Select(token => token.Value!).ToArray();

    [Fact]
    public void FigureDimension_IsTheModelsHiddenSize()
    {
        using var document = ReadJson(RepositoryFiles.PathTo("src", "frontend", "src", "features", "token-embeddings", "aboutExamples.json"));
        using var config = ReadJson(Path.Combine(TokenizerFolder, "config.json"));

        Assert.Equal(config.RootElement.GetProperty("hidden_size").GetInt32(), document.RootElement.GetProperty("dimension").GetInt32());
        Assert.Equal(ModelSpec.Qwen3_0_6B_Base.HiddenSize, document.RootElement.GetProperty("dimension").GetInt32());
    }
}
