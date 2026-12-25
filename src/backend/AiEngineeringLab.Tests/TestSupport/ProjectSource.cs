using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace AiEngineeringLab.Tests.TestSupport;

/// <summary>One C# file of a project of the backend, read as text by the architecture tests.</summary>
/// <param name="Project">The project without its prefix, such as <c>Application</c>.</param>
/// <param name="Folder">Its folder inside the project, with dots, such as <c>UseCases.Chunking</c>; empty at the root.</param>
/// <param name="Path">Its path from the folder of the backend, for the messages of the tests.</param>
/// <param name="Code">Its text without comments.</param>
public sealed partial record ProjectSource(string Project, string Folder, string Path, string Code)
{
    public const string Prefix = "AiEngineeringLab.";

    private static readonly string Backend = RepositoryFiles.PathTo("src", "backend");

    /// <summary>The namespace that the folder asks for.</summary>
    public string ExpectedNamespace => Prefix + Project + (Folder.Length == 0 ? "" : $".{Folder}");

    /// <summary>The names in the code, such as the types it uses, each one once.</summary>
    public IReadOnlySet<string> Names { get; } = Identifier().Matches(Code).Select(match => match.Value).ToHashSet();

    /// <summary>The files of a project written by hand or by EF Core, without the ones that the build creates.</summary>
    public static IReadOnlyList<ProjectSource> Of(string project)
    {
        var root = System.IO.Path.Combine(Backend, Prefix + project);
        return
        [
            .. from file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
               let parts = System.IO.Path.GetRelativePath(root, file).Split('/', '\\')
               where parts[0] is not ("bin" or "obj")
               select new ProjectSource(
                   project, string.Join('.', parts[..^1]), $"{Prefix}{project}/{string.Join('/', parts)}", Comment().Replace(File.ReadAllText(file), "")),
        ];
    }

    /// <summary>The project file.</summary>
    public static XElement ProjectFile(string project) =>
        XElement.Load(System.IO.Path.Combine(Backend, Prefix + project, $"{Prefix}{project}.csproj"));

    // The lookbehind keeps the "//" of an address such as "http://127.0.0.1".
    [GeneratedRegex(@"/\*.*?\*/|(?<!:)//[^\r\n]*", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex(@"\b[A-Za-z_]\w*")]
    private static partial Regex Identifier();
}
