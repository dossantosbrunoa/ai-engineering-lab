using System.Text.RegularExpressions;
using AiEngineeringLab.Tests.TestSupport;

namespace AiEngineeringLab.Tests.Unit.Architecture;

/// <summary>
/// The folders of every feature and the dependencies between them (ADR-021). New features are checked with no change
/// here. The dependencies are found in the source text, because reflection does not show what the body of a method uses.
/// </summary>
public sealed partial class FeatureFoldersTests
{
    /// <summary>What <c>Application/</c> may use from <c>Infrastructure/</c>, besides the feature's options class.</summary>
    private static readonly string[] AllowedInApplication = ["DatabaseErrors", "DatabaseUnavailableException"];

    /// <summary>Access to HTTP, databases and files, which belongs to <c>Infrastructure/</c>.</summary>
    private static readonly string[] ExternalAccess =
        ["HttpClient", "IHttpClientFactory", "DbContext", "EntityFrameworkCore", "Npgsql", "Pgvector", "File", "FileStream", "Directory", "RandomAccess"];

    [Fact]
    public void Files_AreInTheApprovedFolders()
    {
        AssertNone(FeatureSource.All.Where(file => !ApprovedFolder().IsMatch(file.Folder)).Select(file => file.Path));
    }

    [Fact]
    public void InfrastructureRoot_HasOnlyTheOptionsClass()
    {
        AssertNone(FeatureSource.All
            .Where(file => file.Folder == "Infrastructure" && !file.Path.EndsWith("Options.cs", StringComparison.Ordinal))
            .Select(file => file.Path));
    }

    [Fact]
    public void Namespaces_FollowTheFolders()
    {
        AssertNone(FeatureSource.All
            .Where(file => Namespace().Match(file.Code).Groups[1].Value != file.ExpectedNamespace)
            .Select(file => $"{file.Path} is not in the namespace {file.ExpectedNamespace}"));
    }

    [Fact]
    public void Features_DoNotUseEachOther()
    {
        AssertNone(
            from file in FeatureSource.All
            from Match reference in FeatureReference().Matches(file.Code)
            where reference.Groups[1].Value != file.Feature
            select $"{file.Path} uses the feature {reference.Groups[1].Value}");
    }

    [Fact]
    public void Domain_UsesNoOtherFolder()
    {
        AssertNone(UsesOf("Domain", type => LayerOf(type) != "Domain"));
    }

    [Fact]
    public void Infrastructure_UsesOnlyDomainAndTheInterfacesOfApplication()
    {
        AssertNone(UsesOf("Infrastructure", type =>
            LayerOf(type) == "Endpoints" || (LayerOf(type) == "Application" && !FolderOf(type).StartsWith("Application.Interfaces", StringComparison.Ordinal))));
    }

    [Fact]
    public void InfrastructureSubfolders_DoNotUseEachOther()
    {
        AssertNone(
            from file in FeatureSource.All
            where file.Folder.StartsWith("Infrastructure.", StringComparison.Ordinal)
            from type in TypesOf(file.Feature)
            let folder = FolderOf(type)
            where folder.StartsWith("Infrastructure.", StringComparison.Ordinal) && folder.Split('.')[1] != file.Folder.Split('.')[1]
            where Uses(file, type)
            select $"{file.Path} uses {type.FullName}");
    }

    [Fact]
    public void Application_UsesInfrastructureOnlyThroughInterfaces()
    {
        AssertNone(UsesOf("Application", type => LayerOf(type) == "Infrastructure"
            && !AllowedInApplication.Contains(type.Name)
            && !(FolderOf(type) == "Infrastructure" && type.Name.EndsWith("Options", StringComparison.Ordinal))));
    }

    [Fact]
    public void InterfacesOfApplication_UseOnlyDomain()
    {
        AssertNone(UsesOf("Application.Interfaces", type =>
            LayerOf(type) != "Domain" && !FolderOf(type).StartsWith("Application.Interfaces", StringComparison.Ordinal)));
    }

    [Fact]
    public void DomainAndApplication_HaveNoExternalAccess()
    {
        AssertNone(
            from file in FeatureSource.All
            where file.Layer is "Domain" or "Application"
            from name in ExternalAccess.Concat(file.Layer == "Domain" ? ["LabError", "IOptions"] : [])
            where file.Names.Contains(name)
            select $"{file.Path} uses {name}");
    }

    /// <summary>The uses, in the files of a folder and its subfolders, of the feature's own types that are forbidden there.</summary>
    private static IEnumerable<string> UsesOf(string folder, Func<Type, bool> forbidden) =>
        from file in FeatureSource.All
        where file.Folder == folder || file.Folder.StartsWith(folder + ".", StringComparison.Ordinal)
        from type in TypesOf(file.Feature).Where(forbidden)
        where Uses(file, type)
        select $"{file.Path} uses {type.FullName}";

    /// <summary>
    /// Whether the code has the type's name and can see its namespace: by a <c>using</c>, by the qualified name or because
    /// the file is inside it. The name alone is not enough, because a property can have the name of a type.
    /// </summary>
    private static bool Uses(FeatureSource file, Type type)
    {
        var name = NameOf(type);
        return file.Names.Contains(name)
            && ($"{file.ExpectedNamespace}.".StartsWith($"{type.Namespace}.", StringComparison.Ordinal)
                || Regex.IsMatch(file.Code, $@"\b{Regex.Escape(FolderOf(type))}(;|\.{Regex.Escape(name)}\b)"));
    }

    /// <summary>The top-level types of a feature. Types created by the compiler are not included.</summary>
    private static IEnumerable<Type> TypesOf(string feature) => typeof(Program).Assembly.GetTypes().Where(type =>
        !type.IsNested && !type.Name.StartsWith('<')
        && type.Namespace?.StartsWith($"{FeatureSource.FeaturesNamespace}.{feature}.", StringComparison.Ordinal) == true);

    private static string FolderOf(Type type) => string.Join('.', type.Namespace!.Split('.').Skip(4));

    private static string LayerOf(Type type) => FolderOf(type).Split('.')[0];

    private static string NameOf(Type type) => type.Name.Split('`')[0];

    private static void AssertNone(IEnumerable<string> violations)
    {
        var found = violations.ToList();
        Assert.True(found.Count == 0, "See ADR-021 and \"Backend feature layout\" in CLAUDE.md:\n" + string.Join('\n', found));
    }

    [GeneratedRegex(@"^(Endpoints|Domain|Application(\.Results|\.Interfaces(\.Results)?)?|Infrastructure(\.Database(\.(Entities|Repositories|Migrations))?|\.(?!Results$|ReadModels$)\w+)?)$")]
    private static partial Regex ApprovedFolder();

    [GeneratedRegex(@"^\s*namespace\s+([\w.]+)", RegexOptions.Multiline)]
    private static partial Regex Namespace();

    [GeneratedRegex(@"\bFeatures\.(\w+)")]
    private static partial Regex FeatureReference();
}
