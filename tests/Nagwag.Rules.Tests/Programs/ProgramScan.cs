using Nagwag.Rules.Tests.Projects;

namespace Nagwag.Rules.Tests.Programs;

/// <summary>
/// Finds what is wrong with the five programs: a name only one of the two rules files has, a program with no
/// project, or a project in src/ that starts as a program and is not one of the five.
/// </summary>
public static class ProgramScan
{
    /// <summary>The docs' tool is a console tool that draws pictures: it starts, but is not one of the five.</summary>
    private const string DocsTool = "Nagwag.DocDiagrams";

    private const string WebSdk = "Microsoft.NET.Sdk.Web";

    /// <summary>Each fault in how the programs are named and found, as a line saying what is wrong.</summary>
    public static List<string> FindProblems(string root)
    {
        var hosts = ProgramNames.FromHosts(root);
        var mapped = ProgramNames.FromRepoMap(root);
        var named = hosts.Union(mapped ?? []).Order(StringComparer.Ordinal).ToList();

        var problems = new List<string>();
        if (mapped is null)
            problems.Add($"repo-map.md has no sentence starting \"{ProgramNames.Marker}\"");
        if (mapped is not null)
            problems.AddRange(FindDifferences(hosts, mapped));
        problems.AddRange(named.Where(name => !File.Exists(ProjectPath(root, name)))
            .Select(name => $"{name}: no {RepositoryFiles.SourceFolder}/{name}/{name}.csproj"));
        problems.AddRange(FindUnnamedPrograms(root, named));
        return problems;
    }

    /// <summary>A name only one of the two files has, hosts.md's first, each in name order.</summary>
    private static IEnumerable<string> FindDifferences(List<string> hosts, List<string> mapped) =>
        hosts.Except(mapped)
            .Select(name => $"hosts.md names {name}, which repo-map.md does not name as a program")
            .Concat(mapped.Except(hosts)
                .Select(name => $"repo-map.md names {name} as a program, which hosts.md does not name"));

    /// <summary>The projects in src/ that start as a program, other than the named ones and the docs' tool.</summary>
    private static IEnumerable<string> FindUnnamedPrograms(string root, List<string> named)
    {
        string source = Path.Combine(root, RepositoryFiles.SourceFolder);
        if (!Directory.Exists(source)) return [];

        return ProjectFile.ReadAll(source)
            .Where(StartsAsAProgram)
            .Select(project => (Path: RepositoryFiles.PathFromRoot(root, project.FullPath),
                Name: Path.GetFileNameWithoutExtension(project.FullPath)))
            .Where(found => found.Name != DocsTool && !named.Contains(found.Name))
            .OrderBy(found => found.Path, StringComparer.Ordinal)
            .Select(found => $"{found.Path}: starts as a program but is not one of the five");
    }

    /// <summary>Whether the project is built to run: an Exe or WinExe output, or the web SDK.</summary>
    private static bool StartsAsAProgram(ProjectFile project) =>
        string.Equals(project.Sdk, WebSdk, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(project.OutputType, "Exe", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(project.OutputType, "WinExe", StringComparison.OrdinalIgnoreCase);

    /// <summary>Where a program's project file is meant to be.</summary>
    private static string ProjectPath(string root, string name) =>
        Path.Combine(root, RepositoryFiles.SourceFolder, name, $"{name}.csproj");
}
