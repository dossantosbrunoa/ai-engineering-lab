using System.Text;
using System.Text.Json;
using AiEngineeringLab.Api.Features.HybridSearch.Domain;
using AiEngineeringLab.Api.Features.HybridSearch.Infrastructure.Files;

namespace AiEngineeringLab.Tests.Unit.Features.HybridSearch.Infrastructure.Files;

public sealed class ExampleSearchesReaderTests
{
    private static readonly string Sha = new('a', 64);

    private static byte[] ExampleBytes(object examples, string? sha = null) =>
        JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object> { ["corpus_sha256"] = sha ?? Sha, ["examples"] = examples });

    private static object Example(string id, string text, string category = "exact", object? judgments = null) => new Dictionary<string, object>
    {
        ["id"] = id, ["text"] = text, ["language"] = "en", ["category"] = category,
        ["judgments"] = judgments ?? new[] { new Dictionary<string, object> { ["source_id"] = "en:1:0:x", ["grade"] = 2 } },
    };

    [Fact]
    public void ExampleFile_Valid_IsRead()
    {
        var result = ExampleSearchesReader.Parse(ExampleBytes(new[] { Example("e1", "one"), Example("e2", "two", "no-relevant", Array.Empty<object>()) }));

        Assert.Null(result.Unavailable);
        Assert.Equal(["e1", "e2"], result.Set!.Examples.Select(example => example.Id));
        Assert.Empty(result.Set.Examples[1].Judgments);
    }

    public static TheoryData<byte[]> InvalidExampleFiles() =>
    [
        Encoding.UTF8.GetBytes("{ not json"),
        ExampleBytes(new[] { Example("e1", "one") }, sha: "short"),
        ExampleBytes(Array.Empty<object>()),
        ExampleBytes(new[] { Example("e1", "one"), Example("e1", "two") }),
        ExampleBytes(new[] { Example("e1", "same"), Example("e2", "same") }),
        ExampleBytes(new[] { Example("e1", "one", "unknown") }),
        ExampleBytes(new[] { Example("e1", "   ") }),
        ExampleBytes(new[] { Example("e1", new string('a', 601)) }),
        // A lone surrogate, written as a JSON escape (the serializer would not write one). The JSON reader already refuses
        // it, so this case is rejected by the parser; the blank and 601-character cases reach the text validator.
        Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(ExampleBytes(new[] { Example("e1", "LONE") })).Replace("LONE", "a\\ud800b", StringComparison.Ordinal)),
        ExampleBytes(new[] { Example("e1", "one", judgments: new[] { new Dictionary<string, object> { ["source_id"] = "s", ["grade"] = 3 } }) }),
        ExampleBytes(new[] { Example("e1", "one", judgments: new[]
        {
            new Dictionary<string, object> { ["source_id"] = "s", ["grade"] = 2 },
            new Dictionary<string, object> { ["source_id"] = "s", ["grade"] = 1 },
        }) }),
    ];

    [Theory]
    [MemberData(nameof(InvalidExampleFiles))]
    public void ExampleFile_Invalid_IsReported(byte[] bytes) =>
        Assert.Equal(ExampleSearchSet.Invalid, ExampleSearchesReader.Parse(bytes).Unavailable);

    /// <summary>The committed example file (no Wikipedia text) is valid and follows the specification's quotas per language.</summary>
    [Fact]
    public void CommittedExampleFile_FollowsTheQuotas()
    {
        var file = ExampleSearchesReader.Parse(File.ReadAllBytes(RepositoryFiles.PathTo("datasets", "wikipedia", ExampleSearchesReader.FileName))).Set;

        Assert.NotNull(file);
        foreach (var language in new[] { "en", "pt" })
        {
            var counts = file.Examples.Where(example => example.Language == language).GroupBy(example => example.Category).ToDictionary(g => g.Key, g => g.Count());
            Assert.Equal(new Dictionary<string, int>
            {
                ["exact"] = 3, ["other-words"] = 3, ["other-language"] = 2, ["name-and-other-words"] = 1, ["no-relevant"] = 1,
            }, counts);
        }

        Assert.All(file.Examples.Where(example => example.Category == "no-relevant"), example => Assert.DoesNotContain(example.Judgments, judgment => judgment.Grade == 2));
        Assert.All(file.Examples.Where(example => example.Category != "no-relevant"), example => Assert.Contains(example.Judgments, judgment => judgment.Grade == 2));
    }
}
