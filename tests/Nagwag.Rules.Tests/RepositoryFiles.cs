namespace Nagwag.Rules.Tests;

/// <summary>
/// Finds the repository's own files for the rule tests: the root is the folder that holds Nagwag.slnx, and a walk
/// down from it leaves out build output, links, and any checkout kept inside the repository.
/// </summary>
public static class RepositoryFiles
{
    /// <summary>The file that marks the repository's root.</summary>
    public const string SolutionFile = "Nagwag.slnx";

    /// <summary>The top folder that holds the projects we ship.</summary>
    public const string SourceFolder = "src";

    /// <summary>The top folder that holds the test projects.</summary>
    public const string TestsFolder = "tests";

    /// <summary>The file's path from the root, with forward slashes on every platform.</summary>
    public static string PathFromRoot(string root, string file) =>
        Path.GetRelativePath(root, file).Replace('\\', '/');

    /// <summary>Where the project of this name in src/ keeps its file, whether or not it is there.</summary>
    public static string ProjectPath(string root, string name) =>
        Path.Combine(root, SourceFolder, name, $"{name}.csproj");

    /// <summary>The repository's root, found by walking up from the folder the tests run in.</summary>
    public static string FindRoot() => FindRoot(AppContext.BaseDirectory);

    /// <summary>The nearest folder at or above this one that holds Nagwag.slnx.</summary>
    public static string FindRoot(string start)
    {
        var folder = new DirectoryInfo(start);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, SolutionFile)))
            folder = folder.Parent;

        return folder?.FullName ?? throw new DirectoryNotFoundException(SolutionFile);
    }

    /// <summary>Every file below the root whose name matches the pattern, skipping what a walk never enters.</summary>
    public static IEnumerable<string> EnumerateFiles(string root, string pattern)
    {
        // Dot files count as hidden on Linux, and .claude/ holds the files the rules read, so nothing is skipped
        // for its attributes.
        var byName = new EnumerationOptions
        {
            MatchType = MatchType.Simple,
            AttributesToSkip = FileAttributes.None
        };
        Stack<DirectoryInfo> folders = new([new DirectoryInfo(root)]);
        while (folders.Count > 0)
        {
            var folder = folders.Pop();
            foreach (string file in Directory.EnumerateFiles(folder.FullName, pattern, byName))
                yield return file;

            foreach (var child in folder.EnumerateDirectories("*", byName).Where(IsEntered))
                folders.Push(child);
        }
    }

    /// <summary>
    /// A folder below the root is walked unless a build made it, it is a link, or it is another checkout: a linked
    /// worktree marks its top folder with a .git file, a clone with a .git folder.
    /// </summary>
    private static bool IsEntered(DirectoryInfo folder) =>
        folder.Name is not ("bin" or "obj") &&
        folder.LinkTarget is null &&
        !Path.Exists(Path.Combine(folder.FullName, ".git"));
}
