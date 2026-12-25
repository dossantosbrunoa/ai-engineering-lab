using System.Text.RegularExpressions;

namespace AiEngineeringLab.Tests.Unit.Architecture;

/// <summary>
/// The projects of the backend and what each one may use (ADR-022). The compiler already refuses a type of a project
/// that is not referenced; these tests keep the references, the packages and the rules that the compiler cannot see.
/// </summary>
public sealed partial class ProjectLayersTests
{
    private const string Domain = "Domain";
    private const string Application = "Application";
    private const string Infrastructure = "Infrastructure";
    private const string Api = "Api";

    /// <summary>The folder of Infrastructure with the settings and the registrations, which knows all the resources.</summary>
    private const string Composition = "Configuration";

    /// <summary>Folder names that do not say what they hold.</summary>
    private static readonly string[] GenericFolders = ["Services", "Helpers", "Utils", "Common", "Models"];

    /// <summary>Access to HTTP and files that comes with .NET, so no package or reference shows it.</summary>
    private static readonly string[] ExternalAccess =
    [
        "HttpClient", "IHttpClientFactory", "HttpMessageHandler", "Socket", "TcpClient",
        "File", "FileInfo", "FileStream", "Directory", "DirectoryInfo", "StreamReader", "StreamWriter", "RandomAccess",
    ];

    [Theory]
    [InlineData(Domain, new string[0])]
    [InlineData(Application, new[] { Domain })]
    [InlineData(Infrastructure, new[] { Application, Domain })]
    [InlineData(Api, new[] { Application, Domain, Infrastructure })]
    public void EachProject_ReferencesOnlyTheProjectsBelowIt(string project, string[] expected)
    {
        var references = Items(project, "ProjectReference").Select(path => path.Split('/', '\\')[^1][ProjectSource.Prefix.Length..^".csproj".Length]);

        Assert.Equal(expected, references.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(Domain, new[] { "Microsoft.ML.Tokenizers", "Microsoft.ML.Tokenizers.Data.O200kBase" })]
    [InlineData(Application, new[]
    {
        "Microsoft.Extensions.DependencyInjection.Abstractions", "Microsoft.Extensions.Hosting.Abstractions",
        "Microsoft.Extensions.Logging.Abstractions", "Microsoft.Extensions.Options",
    })]
    public void DomainAndApplication_UseOnlyTheApprovedPackages_AndNoWebFramework(string project, string[] approved)
    {
        Assert.Equal("Microsoft.NET.Sdk", ProjectSource.ProjectFile(project).Attribute("Sdk")!.Value);
        Assert.Empty(Items(project, "FrameworkReference"));
        AssertNone(Items(project, "PackageReference").Except(approved).Select(package => $"{project} uses the package {package}"));
    }

    [Theory]
    [InlineData(Domain, new[] { "IOptions", "IServiceCollection", "IServiceProvider", "LabError" })]
    [InlineData(Application, new string[0])]
    public void DomainAndApplication_HaveNoExternalAccess(string project, string[] alsoForbidden)
    {
        AssertNone(
            from file in ProjectSource.Of(project)
            from name in ExternalAccess.Concat(alsoForbidden)
            where file.Names.Contains(name)
            select $"{file.Path} uses {name}");
    }

    [Fact]
    public void Api_UsesInfrastructureOnlyToComposeTheApplication()
    {
        AssertNone(ProjectSource.Of(Api)
            .Where(file => file.Path != "AiEngineeringLab.Api/Program.cs" && file.Code.Contains("AiEngineeringLab.Infrastructure", StringComparison.Ordinal))
            .Select(file => $"{file.Path} uses Infrastructure"));
    }

    [Fact]
    public void Api_HasOnlyTheHttpCodeOfEachLab_InTheFolderOfTheLab()
    {
        var files = ProjectSource.Of(Api).Where(file => file.Folder.Length > 0).ToList();
        AssertNone(files
            .Where(file => file.Folder != "Http" && !LabFile().IsMatch(file.Path))
            .Select(file => $"{file.Path} is not in Http/, nor the Endpoints or Contracts of a lab in Features/<Lab>/"));
        AssertNone(files
            .Where(file => Namespace().Match(file.Code).Groups[1].Value != file.ExpectedNamespace)
            .Select(file => $"{file.Path} is not in the namespace {file.ExpectedNamespace}"));
        AssertNone(
            from file in files
            from Match reference in FeatureReference().Matches(file.Code)
            where file.Folder != $"Features.{reference.Groups[1].Value}"
            select $"{file.Path} uses the feature {reference.Groups[1].Value}");
    }

    [Fact]
    public void UseCases_DoNotUseTheOnesOfAnotherLab_AndCapabilitiesUseNone()
    {
        AssertNone(
            from file in ProjectSource.Of(Application)
            from Match reference in UseCasesReference().Matches(file.Code)
            where !$"{file.Folder}.".StartsWith($"UseCases.{reference.Groups[1].Value}.", StringComparison.Ordinal)
            select $"{file.Path} uses the use cases of {reference.Groups[1].Value}");
    }

    [Fact]
    public void InfrastructureResources_DoNotUseEachOther()
    {
        AssertNone(
            from file in ProjectSource.Of(Infrastructure)
            let resource = file.Folder.Split('.')[0]
            where resource != Composition
            from Match reference in InfrastructureReference().Matches(file.Code)
            let used = reference.Groups[1].Value.Split('.')[0]
            where used != resource && used != Composition
            select $"{file.Path} uses {reference.Value}");
    }

    [Fact]
    public void InfrastructureOfALab_IsUsedOnlyByTheSameLab()
    {
        var labs = ProjectSource.Of(Application).Select(file => file.Folder.Split('.')).Where(folder => folder[0] == "UseCases").Select(folder => folder[1]).ToHashSet();
        AssertNone(
            from file in ProjectSource.Of(Infrastructure)
            let folder = file.Folder.Split('.')
            where folder[0] != Composition
            from Match reference in InfrastructureReference().Matches(file.Code)
            from lab in reference.Groups[1].Value.Split('.').Intersect(labs)
            where !folder.Contains(lab)
            select $"{file.Path} uses {reference.Value}");
    }

    [Theory]
    [InlineData(Domain)]
    [InlineData(Application)]
    [InlineData(Infrastructure)]
    public void Files_AreInAFolderThatSaysWhatItHolds_AndInItsNamespace(string project)
    {
        var files = ProjectSource.Of(project);
        AssertNone(files
            .Where(file => file.Folder.Length == 0 || file.Folder.Split('.').Intersect(GenericFolders).Any())
            .Select(file => $"{file.Path} is at the root or in a generic folder"));
        AssertNone(files
            .Where(file => Namespace().Match(file.Code).Groups[1].Value != file.ExpectedNamespace)
            .Select(file => $"{file.Path} is not in the namespace {file.ExpectedNamespace}"));
    }

    private static IEnumerable<string> Items(string project, string kind) =>
        ProjectSource.ProjectFile(project).Descendants(kind).Select(item => item.Attribute("Include")!.Value);

    private static void AssertNone(IEnumerable<string> violations)
    {
        var found = violations.ToList();
        Assert.True(found.Count == 0, "See ADR-022 and \"Backend architecture\" in CLAUDE.md:\n" + string.Join('\n', found));
    }

    [GeneratedRegex(@"^AiEngineeringLab\.Api/Features/(\w+)/\1(Endpoints|Contracts)\.cs$")]
    private static partial Regex LabFile();

    [GeneratedRegex(@"\bApi\.Features\.(\w+)")]
    private static partial Regex FeatureReference();

    [GeneratedRegex(@"\bAiEngineeringLab\.Infrastructure\.([\w.]+)")]
    private static partial Regex InfrastructureReference();

    [GeneratedRegex(@"\bUseCases\.(\w+)")]
    private static partial Regex UseCasesReference();

    [GeneratedRegex(@"^\s*namespace\s+([\w.]+)", RegexOptions.Multiline)]
    private static partial Regex Namespace();
}
