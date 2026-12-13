using System.Xml.Linq;

namespace Nagwag.Rules.Tests.Projects;

/// <summary>Nagwag.slnx lists every project in src/ and tests/, so none is left out by accident.</summary>
public sealed class SolutionListsEveryProjectTests
{
    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase()
    {
        if (Directory.Exists(_base)) Directory.Delete(_base, recursive: true);
    }

    /// <summary>Every project in the repository's src/ and tests/ is in Nagwag.slnx.</summary>
    [Test]
    public void EveryProject_IsListedInTheSolution()
    {
        var unlisted = FindUnlistedProjects(RepositoryFiles.FindRoot());

        Assert.That(unlisted, Is.Empty);
    }

    /// <summary>The solution's list holds real projects, so the check can't pass on reading nothing.</summary>
    [Test]
    public void TheSolution_ListsRealProjects()
    {
        var listed = ListedProjects(RepositoryFiles.FindRoot());

        Assert.That(listed,
            Is.SupersetOf(new[]
            {
                "tests/Nagwag.Rules.Tests/Nagwag.Rules.Tests.csproj",
                "tests/Nagwag.Storage.Testing/Nagwag.Storage.Testing.csproj"
            }));
    }

    /// <summary>A project the solution doesn't list is named, and one it does list isn't.</summary>
    [Test]
    public void AProjectNotInTheSolution_IsNamed()
    {
        PlantProject("tests/A.Tests/A.Tests.csproj");
        PlantProject("tests/B.Tests/B.Tests.csproj");
        PlantProject("src/Lib/Lib.csproj");
        File.WriteAllText(Path.Combine(_base, "Nagwag.slnx"),
            """
            <Solution>
              <Project Path="tests/A.Tests/A.Tests.csproj" />
            </Solution>
            """);

        var unlisted = FindUnlistedProjects(_base);

        Assert.That(unlisted,
            Is.EqualTo(new[]
            {
                "src/Lib/Lib.csproj (not in Nagwag.slnx)", "tests/B.Tests/B.Tests.csproj (not in Nagwag.slnx)"
            }));
    }

    /// <summary>A project listed inside a folder of the solution counts as listed.</summary>
    [Test]
    public void AProjectInASolutionFolder_IsNotNamed()
    {
        PlantProject("tests/A.Tests/A.Tests.csproj");
        PlantProject("src/Lib/Lib.csproj");
        File.WriteAllText(Path.Combine(_base, "Nagwag.slnx"),
            """
            <Solution>
              <Folder Name="/src/">
                <Project Path="src/Lib/Lib.csproj" />
                <Folder Name="/src/deep/">
                  <Project Path="tests/A.Tests/A.Tests.csproj" />
                </Folder>
              </Folder>
            </Solution>
            """);

        var unlisted = FindUnlistedProjects(_base);

        Assert.That(unlisted, Is.Empty);
    }

    /// <summary>Each project in src/ and tests/ the solution doesn't list, as "path (not in Nagwag.slnx)".</summary>
    private static List<string> FindUnlistedProjects(string root)
    {
        var listed = ListedProjects(root).ToHashSet();

        return ProjectFiles.ReadAll(Path.Combine(root, "src"))
            .Concat(ProjectFiles.ReadAll(Path.Combine(root, "tests")))
            .Select(project => Relative(root, project.FullPath))
            .Where(path => !listed.Contains(path))
            .Select(path => $"{path} (not in Nagwag.slnx)")
            .Order().ToList();
    }

    /// <summary>The path of every project the solution lists, wherever in its folders.</summary>
    private static List<string> ListedProjects(string root) =>
        XDocument.Load(Path.Combine(root, "Nagwag.slnx")).Descendants("Project")
            .Select(project => ((string?)project.Attribute("Path") ?? "").Replace('\\', '/'))
            .ToList();

    /// <summary>A path from the root, with forward slashes.</summary>
    private static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');

    /// <summary>Writes an empty project file, and its folder, into the planted tree.</summary>
    private void PlantProject(string relativePath)
    {
        string path = Path.Combine(_base, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """<Project Sdk="Microsoft.NET.Sdk" />""");
    }
}
