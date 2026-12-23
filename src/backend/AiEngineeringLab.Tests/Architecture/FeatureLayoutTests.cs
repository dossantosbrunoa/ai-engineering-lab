using System.Text.RegularExpressions;

namespace AiEngineeringLab.Tests.Architecture;

/// <summary>
/// The folder and dependency rules of a feature slice (ADR-016), checked on the source files. The checks compare
/// names in the text, not compiled references: they catch ordinary mistakes, not every possible way around a rule.
/// </summary>
public class FeatureLayoutTests
{
    private static readonly Dictionary<string, string[]> AllowedFolders = new()
    {
        ["Domain"] = [],
        ["Infrastructure"] = ["Domain"],
        ["Application"] = ["Domain", "Infrastructure", "Endpoints"],
        ["Endpoints"] = ["Application", "Domain", "Infrastructure"],
    };

    // HTTP, databases, options, logging, file access and the shared error type.
    private static readonly Regex OutsideDomain = new(
        @"AiEngineeringLab\.Api\.Http\b|\bMicrosoft\.(AspNetCore|EntityFrameworkCore|Extensions)\b|\b(Npgsql|Pgvector|System\.IO|System\.Net)\b" +
        @"|\b(LabError|LabProblems|IResult|HttpContext|HttpRequest|HttpClient|IOptions|IConfiguration|IHostEnvironment|IWebHostEnvironment|ILogger|File|Directory|FileStream|RandomAccess)\b");

    /// <summary>Every folder in Features/, so a new feature is checked without being listed here.</summary>
    public static TheoryData<string> Features => [.. Directory.GetDirectories(FeaturesDirectory()).Select(path => Path.GetFileName(path))];

    [Theory]
    [MemberData(nameof(Features))]
    public void Feature_FollowsTheLayout(string feature)
    {
        var root = Path.Combine(FeaturesDirectory(), feature);
        var files = Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories);

        Assert.NotEmpty(files);
        Assert.Empty(files.SelectMany(file =>
            Violations(feature, Path.GetRelativePath(root, file).Replace('\\', '/'), File.ReadAllText(file))));
    }

    [Theory]
    [InlineData("Sample.cs", "")]
    [InlineData("Helpers/Sample.cs", "")]
    [InlineData("Domain/Sample.cs", "namespace AiEngineeringLab.Api.Features.Lab.Application;")]
    [InlineData("Domain/Sample.cs", "using AiEngineeringLab.Api.Features.Lab.Endpoints;")]
    [InlineData("Domain/Sample.cs", "var x = Infrastructure.Reader.Read();")]
    [InlineData("Domain/Sample.cs", "using AiEngineeringLab.Api.Http;")]
    [InlineData("Domain/Sample.cs", "var x = File.ReadAllText(path);")]
    [InlineData("Infrastructure/Sample.cs", "using AiEngineeringLab.Api.Features.Lab.Application;")]
    [InlineData("Infrastructure/Sample.cs", "using AiEngineeringLab.Api.Features.Lab.Endpoints;")]
    [InlineData("Application/Sample.cs", "LabEndpoints.Map();")]
    [InlineData("Endpoints/Sample.cs", "using AiEngineeringLab.Api.Features.Other.Domain;")]
    public void Violation_IsReported(string path, string code) =>
        Assert.NotEmpty(Violations("Lab", path, WithNamespace(path, code)));

    [Theory]
    [InlineData("Domain/Sample.cs", "/// <see cref=\"Infrastructure.Reader\"/> reads the File")]
    [InlineData("Infrastructure/Sample.cs", "using AiEngineeringLab.Api.Features.Lab.Domain;")]
    [InlineData("Application/Sample.cs", "using AiEngineeringLab.Api.Features.Lab.Endpoints;")]
    [InlineData("Endpoints/Sample.cs", "using AiEngineeringLab.Api.Features.Lab.Infrastructure;")]
    public void AllowedCode_IsNotReported(string path, string code) =>
        Assert.Empty(Violations("Lab", path, WithNamespace(path, code)));

    private static string WithNamespace(string path, string code) =>
        code.StartsWith("namespace") ? code : $"{code}\nnamespace AiEngineeringLab.Api.Features.Lab.{path.Split('/')[0]};";

    private static IEnumerable<string> Violations(string feature, string path, string source)
    {
        var parts = path.Split('/');
        if (parts.Length == 1 || !AllowedFolders.TryGetValue(parts[0], out var allowed))
        {
            yield return $"{path}: not in {string.Join("/, ", AllowedFolders.Keys)}/";
            yield break;
        }

        var folder = parts[0];
        // Comments may name any class.
        var code = Regex.Replace(source, @"^\s*//.*$|\s//\s.*$", "", RegexOptions.Multiline);

        var expected = $"AiEngineeringLab.Api.Features.{feature}.{string.Join('.', parts[..^1])}";
        // EF Core generates its migrations with a block namespace, without the semicolon.
        if (!Regex.IsMatch(code, $@"^namespace {Regex.Escape(expected)}(;|\s*$)", RegexOptions.Multiline))
        {
            yield return $"{path}: the namespace is not {expected}";
        }

        foreach (Match match in Regex.Matches(code, @"\bAiEngineeringLab\.Api\.Features\.(\w+)"))
        {
            if (match.Groups[1].Value != feature) yield return $"{path}: uses the feature {match.Groups[1].Value}";
        }

        foreach (var other in AllowedFolders.Keys.Where(name => name != folder && !allowed.Contains(name)))
        {
            if (Regex.IsMatch(code, $@"\bFeatures\.{feature}\.{other}\b|(?<!\.)\b{other}\.[A-Z]")) yield return $"{path}: uses {other}/";
        }

        if (folder == "Domain" && OutsideDomain.Match(code) is { Success: true } outside)
        {
            yield return $"{path}: uses {outside.Value}";
        }

        // Application may use the contracts, which share the namespace of the endpoint classes.
        if (folder == "Application" && Regex.Match(code, @"\b\w+Endpoints\b") is { Success: true } endpoint)
        {
            yield return $"{path}: uses {endpoint.Value}";
        }
    }

    private static string FeaturesDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "datasets"))) directory = directory.Parent;
        Assert.NotNull(directory);
        return Path.Combine(directory.FullName, "src", "backend", "AiEngineeringLab.Api", "Features");
    }
}
