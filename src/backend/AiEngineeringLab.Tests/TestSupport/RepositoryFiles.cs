namespace AiEngineeringLab.Tests.TestSupport;

/// <summary>
/// Finds files of the repository, such as datasets, the frontend's fixed examples and the fixtures, from the folder
/// where the tests run.
/// </summary>
public static class RepositoryFiles
{
    private static readonly Lazy<string> RootFolder = new(FindRoot);

    public static string Root => RootFolder.Value;

    /// <summary>The full path of a file or folder, given its parts from the root of the repository.</summary>
    public static string PathTo(params string[] parts) => Path.Combine([Root, .. parts]);

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "compose.yaml"))) directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("The tests run outside the repository: no parent folder has compose.yaml.");
    }
}
