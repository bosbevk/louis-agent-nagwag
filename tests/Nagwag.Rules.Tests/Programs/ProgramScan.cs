using Nagwag.Rules.Tests.Projects;

namespace Nagwag.Rules.Tests.Programs;

/// <summary>
/// Finds what is wrong with the five programs: a name only one of the two rules files has, a program with no
/// project, or a project in src/ that starts as a program and is neither one of the five nor a console tool.
/// </summary>
public static class ProgramScan
{
    /// <summary>The console tools, started by hand on a developer's machine, so none is one of the five.</summary>
    private static readonly string[] ConsoleTools = ["Nagwag.Bench.Cli", "Nagwag.DocDiagrams"];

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
        problems.AddRange(named.Where(name => !File.Exists(RepositoryFiles.ProjectPath(root, name)))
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

    /// <summary>The projects in src/ that start as a program, bar the named ones and the console tools.</summary>
    private static IEnumerable<string> FindUnnamedPrograms(string root, List<string> named)
    {
        string source = Path.Combine(root, RepositoryFiles.SourceFolder);
        if (!Directory.Exists(source)) return [];

        return ProjectFile.ReadAll(source)
            .Where(project => StartsAsAProgram(project) && !IsAConsoleTool(project))
            .Where(project => !named.Contains(Path.GetFileNameWithoutExtension(project.FullPath)))
            .Select(project => RepositoryFiles.PathFromRoot(root, project.FullPath))
            .Order(StringComparer.Ordinal)
            .Select(path => $"{path}: starts as a program but is not one of the five");
    }

    /// <summary>Whether the project is built to run: an Exe or WinExe output, or the web SDK.</summary>
    private static bool StartsAsAProgram(ProjectFile project) =>
        project.UsesTheWebSdk ||
        string.Equals(project.OutputType, "Exe", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(project.OutputType, "WinExe", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the project is one of the console tools, which a web project never is.</summary>
    private static bool IsAConsoleTool(ProjectFile project) =>
        !project.UsesTheWebSdk && ConsoleTools.Contains(Path.GetFileNameWithoutExtension(project.FullPath));
}
