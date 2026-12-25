using System.Text.RegularExpressions;

namespace AiEngineeringLab.Tests.TestSupport;

/// <summary>
/// One C# file of a lab that still has all its layers in the API, read as text by the architecture tests. The files of a
/// migrated lab (ADR-022) are directly in its folder; <c>ProjectLayersTests</c> and <c>LayerServicesTests</c> check them.
/// </summary>
/// <param name="Feature">The feature it belongs to, such as <c>HybridSearch</c>.</param>
/// <param name="Folder">Its folder inside the feature, with dots, such as <c>Infrastructure.Database</c>.</param>
/// <param name="Path">Its path from the folder with all the features, for the messages of the tests.</param>
/// <param name="Code">Its text without comments.</param>
public sealed partial record FeatureSource(string Feature, string Folder, string Path, string Code)
{
    public const string FeaturesNamespace = "AiEngineeringLab.Api.Features";

    private static readonly Lazy<IReadOnlyList<FeatureSource>> Files = new(ReadAll);

    public static IReadOnlyList<FeatureSource> All => Files.Value;

    /// <summary>The first folder: <c>Endpoints</c>, <c>Application</c>, <c>Domain</c> or <c>Infrastructure</c>.</summary>
    public string Layer => Folder.Split('.')[0];

    /// <summary>The namespace that the folder asks for.</summary>
    public string ExpectedNamespace => $"{FeaturesNamespace}.{Feature}" + (Folder.Length == 0 ? "" : $".{Folder}");

    /// <summary>The names in the code, such as the types it uses, each one once.</summary>
    public IReadOnlySet<string> Names { get; } = Identifier().Matches(Code).Select(match => match.Value).ToHashSet();

    private static List<FeatureSource> ReadAll()
    {
        var root = RepositoryFiles.PathTo("src", "backend", "AiEngineeringLab.Api", "Features");
        var files = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).Select(file => Read(root, file))
            .Where(file => file.Folder.Length > 0).ToList();
        return files.Count > 0 ? files : throw new InvalidOperationException($"No C# file was found in {root}.");
    }

    private static FeatureSource Read(string root, string file)
    {
        var path = System.IO.Path.GetRelativePath(root, file).Replace('\\', '/');
        var parts = path.Split('/');
        return new FeatureSource(parts[0], string.Join('.', parts[1..^1]), path, Comment().Replace(File.ReadAllText(file), ""));
    }

    // The lookbehind keeps the "//" of an address such as "http://127.0.0.1".
    [GeneratedRegex(@"/\*.*?\*/|(?<!:)//[^\r\n]*", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"\b[A-Za-z_]\w*")]
    private static partial Regex Identifier();
}
