namespace Nagwag.Bench.Cli.Tests;

/// <summary>The repository the tests run in, for the files they read from it as they are committed.</summary>
internal static class RepositoryFolder
{
    /// <summary>The file that marks the repository's root.</summary>
    private const string Solution = "Nagwag.slnx";

    /// <summary>The full path of a file or folder, given from the repository's root.</summary>
    public static string PathOf(string relativePath) => Path.Combine(FindRoot(), relativePath);

    /// <summary>The folder holding Nagwag.slnx, found by climbing from where the tests run.</summary>
    private static string FindRoot()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, Solution)))
        {
            folder = folder.Parent;
        }

        Assert.That(folder, Is.Not.Null, "The tests don't run inside the repository.");
        return folder!.FullName;
    }
}
