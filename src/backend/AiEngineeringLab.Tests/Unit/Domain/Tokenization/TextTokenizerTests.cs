using AiEngineeringLab.Domain.Tokenization;
using Microsoft.ML.Tokenizers;

namespace AiEngineeringLab.Tests.Unit.Domain.Tokenization;

/// <summary>
/// Runs the real tokenizer (Microsoft.ML.Tokenizers 3.0.0, o200k_base). Expected IDs below were observed
/// with that package and encoding during LAB-006 planning (then LAB-002; docs/labs/LAB-006-tokenization.md, "Static samples")
/// and are checked again here together with invariants that do not depend on any particular ID.
/// </summary>
public sealed class TextTokenizerTests
{
    [Fact]
    public void Names_IdentifyTheTokenizerThatRuns()
    {
        Assert.Equal("Tiktoken (Microsoft.ML.Tokenizers 3.0.0)", TextTokenizer.TokenizerName);
        Assert.Equal("o200k_base", TextTokenizer.EncodingName);
    }

    private static readonly string[] SampleFiles = ["portuguese.txt", "english.txt", "japanese.txt", "sample.json", "csharp.txt"];

    private static string Sample(string fileName) => File.ReadAllText(RepositoryFiles.PathTo("datasets", "tokenization", fileName));

    // ---- The bundled samples (datasets/tokenization) ----

    [Fact]
    public void SampleFiles_HaveLfLineEndingsAndNoFinalNewline()
    {
        foreach (var fileName in SampleFiles)
        {
            var text = Sample(fileName);
            Assert.DoesNotContain('\r', text);
            Assert.False(text.EndsWith('\n'), fileName);
        }
    }

    [Fact]
    public void PortugueseSample_SharesASubwordBetweenDifferentWords()
    {
        var tokens = TextTokenizer.Encode(Sample("portuguese.txt"));
        var values = tokens.Select(t => t.Value).ToArray();

        // "programador" = " program" + "ador" and "programar" = " program" + "ar": one ID inside two words.
        var program = tokens.Where(t => t.Value == " program").ToArray();
        Assert.Equal(2, program.Length);
        Assert.All(program, t => Assert.Equal(2193, t.Id));
        Assert.Equal("ador", values[program[0].Index + 1]);
        Assert.Equal("ar", values[program[1].Index + 1]);

        // Same root, not always shared: "programação" and "programa" are single tokens here.
        Assert.Contains(" programação", values);
        Assert.Contains(" programa", values);
    }

    [Fact]
    public void EnglishSample_SharesASubwordBetweenDifferentWords()
    {
        var tokens = TextTokenizer.Encode(Sample("english.txt"));
        var values = tokens.Select(t => t.Value).ToArray();

        // "redeveloped" = " rede" + "veloped" and "undeveloped" = " unde" + "veloped".
        var veloped = tokens.Where(t => t.Value == "veloped").ToArray();
        Assert.Equal(2, veloped.Length);
        Assert.All(veloped, t => Assert.Equal(112997, t.Id));
        Assert.Equal(" rede", values[veloped[0].Index - 1]);
        Assert.Equal(" unde", values[veloped[1].Index - 1]);

        // "developer" is one token: words with the same root are not always split the same way.
        Assert.Contains(" developer", values);
    }

    // Recorded with Microsoft.ML.Tokenizers 3.0.0, o200k_base (EncodeToIds on the dataset files): JSON and C# on
    // 2026-11-27, Portuguese, English and Japanese on 2026-11-29. A vocabulary or library change makes this fail.
    [Theory]
    [InlineData("portuguese.txt", new[] { 46, 2193, 3723, 50420, 3030, 108504, 334, 98358, 1209, 2193, 277, 1713, 17957, 13 })]
    [InlineData("english.txt", new[] { 32, 24261, 23286, 112997, 290, 63111, 112997, 3490, 13 })]
    [InlineData("japanese.txt", new[] { 5662, 77764, 4025, 11415, 122369, 1395, 16056, 18368, 38236, 7277, 5662, 77764, 4025, 3385, 9007, 38236, 5280, 2957, 67361, 39065, 158556, 5584, 15121, 788 })]
    [InlineData("sample.json", new[] { 745, 220, 392, 897, 1243, 392, 21020, 1150, 220, 392, 477, 1243, 220, 1130, 412, 220, 392, 23663, 1243, 392, 118337, 1092, 92 })]
    [InlineData("csharp.txt", new[] { 1465, 1534, 314, 4021, 2570, 32402, 9267, 4177 })]
    public void Samples_ProduceTheRecordedIds(string fileName, int[] expectedIds)
    {
        Assert.Equal(expectedIds, TextTokenizer.Encode(Sample(fileName)).Select(t => t.Id));
    }

    [Fact]
    public void JapaneseSample_RepeatsIds()
    {
        var tokens = TextTokenizer.Encode(Sample("japanese.txt"));

        // "トークン" appears twice and produces the same IDs both times.
        Assert.Equal(2, tokens.Count(t => t.Id == 5662 && t.Value == "ト"));
        Assert.Equal(2, tokens.Count(t => t.Id == 77764 && t.Value == "ーク"));
    }

    // ---- Letter case and spaces ----

    [Fact]
    public void Capitalization_ChangesTheTokens()
    {
        var tokens = TextTokenizer.Encode("Hello WORLD hello");

        Assert.Equal(["Hello", " WORLD", " hello"], tokens.Select(t => t.Value));
        Assert.Equal([13225, 79618, 40617], tokens.Select(t => t.Id));
    }

    [Fact]
    public void LeadingSpace_IsPartOfTheToken()
    {
        var withSpace = TextTokenizer.Encode("a program").Last();
        var withoutSpace = TextTokenizer.Encode("program").Single();

        Assert.Equal(" program", withSpace.Value);
        Assert.Equal("program", withoutSpace.Value);
        Assert.NotEqual(withSpace.Id, withoutSpace.Id);
    }

    // ---- Examples of LAB-006 (refinement of 2026-12-12): the texts the About conclusion names, and the ` world` evidence ----
    // Observed with the API on 2026-12-12 and recorded in docs/labs/LAB-006-tokenization.md
    // ("Statements in the UI and where they come from"). If one of them fails, the About text must change too.
    // The frontend test "names in the … conclusion exactly the example texts checked by the backend tests" reads this
    // file: keep these string literals.

    [Fact]
    public void LeadingSpace_World_HasItsOwnId()
    {
        Assert.Equal(new[] { 2375 }, TextTokenizer.Encode(" world").Select(t => t.Id));
        Assert.Equal(new[] { 24169 }, TextTokenizer.Encode("world").Select(t => t.Id));
    }

    [Theory]
    [InlineData("house", new[] { 9983 })] // as in EXP-002 (en-US conclusion)
    [InlineData("tempo", new[] { 109378 })] // pt-BR conclusion
    [InlineData("xqzpt", new[] { 87, 80, 89, 555 })] // both conclusions
    public void SameLength_CanProduceDifferentTokenCounts(string text, int[] expectedIds)
    {
        Assert.Equal(5, text.Length);
        Assert.Equal(expectedIds, TextTokenizer.Encode(text).Select(t => t.Id));
    }

    [Theory]
    [InlineData("The dog bit the man.", "The man bit the dog.", new[] { 976, 6446, 3546, 290, 873, 13 }, new[] { 976, 873, 3546, 290, 6446, 13 })]
    [InlineData(
        "O cachorro mordeu o homem.",
        "O homem mordeu o cachorro.",
        new[] { 46, 168983, 284, 14735, 84, 293, 23806, 13 },
        new[] { 46, 23806, 284, 14735, 84, 293, 168983, 13 })]
    public void WordOrder_SameIds_DifferentSequence(string first, string second, int[] firstIds, int[] secondIds)
    {
        var a = TextTokenizer.Encode(first).Select(t => t.Id).ToArray();
        var b = TextTokenizer.Encode(second).Select(t => t.Id).ToArray();

        Assert.Equal(firstIds, a);
        Assert.Equal(secondIds, b);
        // The same IDs, the same number of times, in another order.
        Assert.Equal(a.Order(), b.Order());
        Assert.NotEqual(a, b);
    }

    [Theory]
    [InlineData("I sat by the river bank.", "I deposited money at the bank.", " bank", 6922)] // as in LAB-003
    [InlineData("Sentei no banco da praça.", "Depositei dinheiro no banco.", " banco", 46197)] // the pt-BR sentences of LAB-003
    public void SameWord_DifferentMeanings_SameId(string first, string second, string word, int expectedId)
    {
        foreach (var text in new[] { first, second })
        {
            var token = Assert.Single(TextTokenizer.Encode(text), t => t.Value == word);
            Assert.Equal(expectedId, token.Id);
        }
    }

    // ---- Line breaks, partial characters and special tokens ----

    [Fact]
    public void CrLf_IsKeptAsReceived()
    {
        var tokens = TextTokenizer.Encode("a\r\nb");

        Assert.Contains(tokens, t => t.Value == "\r\n");
    }

    [Fact]
    public void Emoji_PartialCharacterTokensHaveNoValue_ButKeepTheirIds()
    {
        const string text = "Hi 👋🏽";
        var tokens = TextTokenizer.Encode(text);
        var ids = tokens.Select(t => t.Id).ToArray();

        // Recorded on 2026-11-29 (Microsoft.ML.Tokenizers 3.0.0, o200k_base) and cited by the spec's statement table:
        // four tokens hold only bytes of 👋 and of the skin-tone modifier, so none of them is text on its own.
        Assert.Equal(new[] { 12194, 61138, 233, 52622, 121 }, ids);
        Assert.Equal(new string?[] { "Hi", null, null, null, null }, tokens.Select(t => t.Value));

        // Token 61138 starts at the space (index 2): it holds the space plus the first bytes of 👋.
        var library = TextTokenizer.Tokenizer.EncodeToTokens(text, out _);
        Assert.Equal(61138, library[1].Id);
        Assert.Equal(2, library[1].Offset.Start.Value);
        Assert.Equal(' ', text[2]);
        // No value is a replacement character.
        Assert.DoesNotContain(tokens, t => t.Value?.Contains('�') == true);

        // Nothing is lost: same IDs as EncodeToIds, and the complete sequence decodes to the input.
        Assert.Equal(TextTokenizer.Tokenizer.EncodeToIds(text), ids);
        Assert.Equal(text, TextTokenizer.Tokenizer.Decode(ids));
        Assert.Equal(TextTokenizer.Tokenizer.CountTokens(text), tokens.Count);
    }

    [Fact]
    public void SpecialTokenText_IsEncodedAsTheSpecialToken()
    {
        // Approved policy: the library's behavior is kept. "<|endoftext|>" becomes the special token 199999.
        var tokens = TextTokenizer.Encode("<|endoftext|> end");

        Assert.Equal(199999, tokens[0].Id);
        Assert.Equal("<|endoftext|>", tokens[0].Value);
    }

    // ---- Repeated runs and shared instance ----

    [Fact]
    public void ConcurrentRuns_OnTheSharedTokenizer_MatchASeparateSequentialTokenizer()
    {
        // Every iteration encodes a different text, so concurrent calls also hit tokens the shared
        // instance has not seen yet. A separate instance, used sequentially, gives the reference.
        string[] files = ["portuguese.txt", "english.txt", "japanese.txt", "sample.json", "csharp.txt"];
        var samples = string.Join('\n', files.Select(Sample));
        var texts = Enumerable.Range(0, Environment.ProcessorCount * 32)
            .Select(i => $"{samples} item{i} x{i * 7919:x} Ü{i}ção 👋🏽 {new string((char)('a' + i % 26), i % 9 + 1)}")
            .ToArray();
        var reference = TiktokenTokenizer.CreateForEncoding("o200k_base");
        var expected = texts.Select(text => reference.EncodeToIds(text).ToArray()).ToArray();

        var results = new int[texts.Length][];
        Parallel.For(0, texts.Length, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount * 2 },
            i => results[i] = TextTokenizer.Encode(texts[i]).Select(t => t.Id).ToArray());

        for (var i = 0; i < texts.Length; i++) Assert.Equal(expected[i], results[i]);
    }

    [Fact]
    public void RepeatedRuns_ReturnTheSameSequence()
    {
        var text = Sample("japanese.txt");

        Assert.Equal(TextTokenizer.Encode(text), TextTokenizer.Encode(text));
    }
}
