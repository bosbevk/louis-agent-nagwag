namespace Nagwag.Rules.Tests.Projects.References;

/// <summary>
/// Finds which of our projects one of them reaches, straight or through another, since the code of each comes along. It
/// also plants the small trees of projects that show a wall is seen to be broken.
/// </summary>
public static class ProjectReach
{
    /// <summary>The names of our projects that this one in src/ reaches.</summary>
    public static HashSet<string> Of(string root, string project) =>
        ReferencesOf(RepositoryFiles.ProjectPath(root, project)).ToHashSet();

    /// <summary>Writes a project in this tree's src/ that references these others beside it.</summary>
    public static void Plant(string root, string name, params string[] references)
    {
        string path = RepositoryFiles.ProjectPath(root, name);
        var items = references.Select(other => $"<ProjectReference Include=\"..\\{other}\\{other}.csproj\" />");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path,
            $"<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup>{string.Concat(items)}</ItemGroup></Project>");
    }

    /// <summary>The names of the projects this one references, and of those they reference in turn.</summary>
    private static IEnumerable<string> ReferencesOf(string projectPath) =>
        ProjectFile.Read(projectPath).ReferencedPaths()
            .SelectMany(path => ReferencesOf(path).Prepend(Path.GetFileNameWithoutExtension(path)));
}
