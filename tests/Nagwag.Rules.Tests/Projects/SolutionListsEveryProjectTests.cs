using System.Xml.Linq;
using Nagwag.Rules.Tests.Projects.Packages;

namespace Nagwag.Rules.Tests.Projects;

/// <summary>
/// Nagwag.slnx lists every project in src/ and tests/, so none is left out by accident, and nothing else, since a
/// restore of the solution reads every project it lists.
/// </summary>
public sealed class SolutionListsEveryProjectTests
{
    /// <summary>The solution's element for a project, which its reader matches whatever the case.</summary>
    private const string ProjectElement = "Project";

    /// <summary>The attribute that holds a project's path, which its reader matches exactly.</summary>
    private const string PathAttribute = "Path";

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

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
        Plant(RepositoryFiles.SolutionFile,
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
        Plant(RepositoryFiles.SolutionFile,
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

    /// <summary>Every project the repository's solution lists is one of our C# projects in src/ or tests/.</summary>
    [Test]
    public void EveryProjectTheSolutionLists_IsOneOfOurs()
    {
        var foreign = FindForeignEntries(RepositoryFiles.FindRoot());

        Assert.That(foreign, Is.Empty);
    }

    /// <summary>
    /// An entry the solution lists that is no C# project of ours in src/ or tests/ is named, whatever the case of its
    /// element, since a restore of the solution reads it.
    /// </summary>
    [Test]
    [TestCase("""<Project Path="docs/notes.xml" Type="C#" />""", "docs/notes.xml")]
    [TestCase("""<project Path="docs/notes.xml" Type="C#" />""", "docs/notes.xml")]
    [TestCase("""<Project Path="docs/X/X.csproj" />""", "docs/X/X.csproj")]
    [TestCase("""<Project Path="src/Missing/Missing.csproj" />""", "src/Missing/Missing.csproj")]
    public void AnEntryThatIsNotOneOfOurProjects_IsNamed(string entry, string path)
    {
        PlantProject("tests/A.Tests/A.Tests.csproj");
        PlantProject("docs/X/X.csproj");
        Plant("docs/notes.xml", """<Project InitialTargets="Run"><Target Name="Run" /></Project>""");
        Plant(RepositoryFiles.SolutionFile,
            $"<Solution><Project Path=\"tests/A.Tests/A.Tests.csproj\" />{entry}</Solution>");

        var foreign = FindForeignEntries(_base);

        Assert.That(foreign, Is.EqualTo(new[] { $"{path} (in Nagwag.slnx, not one of our projects)" }));
    }

    /// <summary>An entry with backslashes, or one that starts at ./, still names one of our projects.</summary>
    [Test]
    public void AnEntryWrittenAnotherWay_IsNotNamed()
    {
        PlantProject("tests/A.Tests/A.Tests.csproj");
        PlantProject("src/Lib/Lib.csproj");
        Plant(RepositoryFiles.SolutionFile,
            """
            <Solution>
              <Project Path="tests\A.Tests\A.Tests.csproj" />
              <Folder Name="/src/"><Project Path="./src/Lib/Lib.csproj" /></Folder>
            </Solution>
            """);

        var foreign = FindForeignEntries(_base);

        Assert.That(foreign, Is.Empty);
    }

    /// <summary>
    /// Each project the solution lists that the walk doesn't find as a C# project in src/ or tests/, as "path (in
    /// Nagwag.slnx, not one of our projects)".
    /// </summary>
    private static List<string> FindForeignEntries(string root)
    {
        var walk = BuildFileWalk.Of(root);

        return ListedProjects(root)
            .Where(path => !walk.ListsProject(path))
            .Select(path => $"{path} (in {RepositoryFiles.SolutionFile}, not one of our projects)")
            .Order().ToList();
    }

    /// <summary>Each project in src/ and tests/ the solution doesn't list, as "path (not in Nagwag.slnx)".</summary>
    private static List<string> FindUnlistedProjects(string root)
    {
        var listed = ListedProjects(root).ToHashSet();

        return ProjectFile.ReadAll(Path.Combine(root, RepositoryFiles.SourceFolder))
            .Concat(ProjectFile.ReadAll(Path.Combine(root, RepositoryFiles.TestsFolder)))
            .Select(project => RepositoryFiles.PathFromRoot(root, project.FullPath))
            .Where(path => !listed.Contains(path))
            .Select(path => $"{path} (not in {RepositoryFiles.SolutionFile})")
            .Order().ToList();
    }

    /// <summary>
    /// The path from the root of every project the solution lists, wherever in its folders, read as the solution's own
    /// reader reads it: a Project element in any case, its Path attribute exactly, trimmed, with either slash.
    /// </summary>
    private static List<string> ListedProjects(string root) =>
        XDocument.Load(Path.Combine(root, RepositoryFiles.SolutionFile)).Descendants()
            .Where(element => string.Equals(element.Name.LocalName, ProjectElement, StringComparison.OrdinalIgnoreCase))
            .Select(project => ((string?)project.Attribute(PathAttribute) ?? "").Trim().Replace('\\', '/'))
            .Select(path => RepositoryFiles.PathFromRoot(root, Path.GetFullPath(Path.Combine(root, path))))
            .ToList();

    /// <summary>Writes an empty project file, and its folder, into the planted tree.</summary>
    private void PlantProject(string relativePath) => Plant(relativePath, """<Project Sdk="Microsoft.NET.Sdk" />""");

    /// <summary>Writes a file with this text, and its folder, into the planted tree.</summary>
    private void Plant(string relativePath, string text)
    {
        string path = Path.Combine(_base, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }
}
