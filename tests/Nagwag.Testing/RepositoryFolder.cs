using System.Runtime.CompilerServices;

namespace Nagwag.Testing;

/// <summary>The repository that holds the committed files the tests read.</summary>
public static class RepositoryFolder
{
    /// <summary>The file that marks the repository's root.</summary>
    private const string Solution = "Nagwag.slnx";

    /// <summary>The full path in the repository that holds the test output.</summary>
    public static string PathOf(string relativePath) =>
        Path.Combine(FindRoot(TestContext.CurrentContext.TestDirectory), relativePath);

    /// <summary>The full path in the repository that holds the caller's source file.</summary>
    public static string PathFromSource(string relativePath, [CallerFilePath] string sourceFile = "") =>
        Path.Combine(FindRoot(Path.GetDirectoryName(sourceFile)!), relativePath);

    /// <summary>The nearest folder at or above the starting folder that holds Nagwag.slnx.</summary>
    private static string FindRoot(string start)
    {
        var folder = new DirectoryInfo(start);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, Solution)))
        {
            folder = folder.Parent;
        }

        Assert.That(folder, Is.Not.Null, $"Could not find {Solution} at or above {start}.");
        return folder!.FullName;
    }
}
