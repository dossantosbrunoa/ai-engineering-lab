using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AiEngineeringLab.Tests.TestSupport;

/// <summary>
/// Compares a whole JSON response with a file of <c>Fixtures/</c>: the names, order and values of every property, so a
/// change of the public contract cannot pass unnoticed.
/// </summary>
public static class JsonSnapshot
{
    // Logarithms can differ in the last digit between operating systems.
    private const int Decimals = 10;

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static void AssertMatches(string feature, string file, JsonNode actual)
    {
        var path = RepositoryFiles.PathTo("src", "backend", "AiEngineeringLab.Tests", "Fixtures", feature, file);
        var expected = JsonNode.Parse(File.ReadAllText(path))!;
        Assert.Equal(Text(expected), Text(actual));
    }

    private static string Text(JsonNode node) => Rounded(node)!.ToJsonString(Indented);

    private static JsonNode? Rounded(JsonNode? node) => node switch
    {
        JsonObject item => new JsonObject(item.Select(property => KeyValuePair.Create(property.Key, Rounded(property.Value)))),
        JsonArray list => new JsonArray([.. list.Select(Rounded)]),
        JsonValue value when value.GetValueKind() == JsonValueKind.Number => JsonValue.Create(Math.Round(value.GetValue<double>(), Decimals)),
        _ => node?.DeepClone(),
    };
}
