using System.Text.RegularExpressions;

namespace Nagwag.Rules.Tests.Projects;

/// <summary>
/// Keeps test code apart: a test project references no other test project, and what is shared between them is a
/// support library or a test's own program in tests/, which is no test project, holds no test, and that nothing in
/// src/ references.
/// </summary>
public sealed partial class TestProjectReferenceTests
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

    /// <summary>No test project in the repository references another test project.</summary>
    [Test]
    public void NoTestProject_ReferencesAnotherTestProject()
    {
        var leaning = FindTestProjectsReferencingTestProjects(RepositoryFiles.FindRoot());

        Assert.That(leaning, Is.Empty);
    }

    /// <summary>Every project in tests/ that takes no test SDK sets IsTestProject to false.</summary>
    [Test]
    public void EverySupportProject_SetsIsTestProjectToFalse()
    {
        var unmarked = FindSupportProjectsNotMarked(RepositoryFiles.FindRoot());

        Assert.That(unmarked, Is.Empty);
    }

    /// <summary>No support project holds a test.</summary>
    [Test]
    public void NoSupportProject_HoldsATest()
    {
        var holding = FindSupportProjectsHoldingTests(RepositoryFiles.FindRoot());

        Assert.That(holding, Is.Empty);
    }

    /// <summary>No project in src/ references a support project.</summary>
    [Test]
    public void NoSourceProject_ReferencesASupportProject()
    {
        var referencing = FindSourceProjectsReferencingSupport(RepositoryFiles.FindRoot());

        Assert.That(referencing, Is.Empty);
    }

    /// <summary>The scan reads real test and support projects, so it can't pass on nothing.</summary>
    [Test]
    public void TheScan_ReadsRealTestAndSupportProjects()
    {
        string root = RepositoryFiles.FindRoot();

        var projects = ReadTestsFolder(root).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(projects.Where(project => project.IsTestProject()).Select(Name),
                Is.SupersetOf(new[] { "Nagwag.Rules.Tests", "Nagwag.Storage.Tests" }),
                "the test projects were found");
            Assert.That(projects.Where(project => !project.IsTestProject()).Select(Name),
                Is.SupersetOf(new[] { "Nagwag.Devices.Service.FailingHost", "Nagwag.Storage.Testing" }),
                "the support projects were found");
        });
    }

    /// <summary>A test project that references a test project is named; one that references support isn't.</summary>
    [Test]
    public void ATestProjectReferencingATestProject_IsNamed()
    {
        PlantTestProject("A.Tests");
        PlantTestProject("B.Tests", "A.Tests");
        PlantSupport("Shared", marked: true);
        PlantTestProject("C.Tests", "Shared");

        var leaning = FindTestProjectsReferencingTestProjects(_base);

        Assert.That(leaning,
            Is.EqualTo(new[] { "tests/B.Tests/B.Tests.csproj references tests/A.Tests/A.Tests.csproj" }));
    }

    /// <summary>A support project that doesn't set IsTestProject to false is named, one that does isn't.</summary>
    [Test]
    public void ASupportProjectWithoutIsTestProjectFalse_IsNamed()
    {
        PlantSupport("Marked", marked: true);
        PlantSupport("Unmarked", marked: false);

        var unmarked = FindSupportProjectsNotMarked(_base);

        Assert.That(unmarked, Is.EqualTo(new[] { "tests/Unmarked/Unmarked.csproj" }));
    }

    /// <summary>A support project with a test in it is named, whether the test is a [Test] or a [TestCase].</summary>
    [Test]
    public void ASupportProjectHoldingATest_IsNamed()
    {
        PlantSupport("Quiet", marked: true);
        PlantSupport("HoldsTest", marked: true);
        PlantSupport("HoldsCase", marked: true);
        File.WriteAllText(Path.Combine(_base, "tests/Quiet/Fake.cs"), "class Fake { }");
        File.WriteAllText(Path.Combine(_base, "tests/HoldsTest/T.cs"), "class T { [Test] void M() { } }");
        File.WriteAllText(Path.Combine(_base, "tests/HoldsCase/T.cs"), "class T { [TestCase(1)] void M(int a) { } }");

        var holding = FindSupportProjectsHoldingTests(_base);

        Assert.That(holding,
            Is.EqualTo(new[] { "tests/HoldsCase/HoldsCase.csproj", "tests/HoldsTest/HoldsTest.csproj" }));
    }

    /// <summary>A src project that references a support project is named; one that references src isn't.</summary>
    [Test]
    public void ASourceProjectReferencingASupportProject_IsNamed()
    {
        PlantSupport("Shared", marked: true);
        Plant("src/Lib/Lib.csproj", Project("", ""));
        Plant("src/Bad/Bad.csproj", Project("", Reference("../../tests/Shared/Shared.csproj")));
        Plant("src/Good/Good.csproj", Project("", Reference("../Lib/Lib.csproj")));

        var referencing = FindSourceProjectsReferencingSupport(_base);

        Assert.That(referencing, Is.EqualTo(new[] { "src/Bad/Bad.csproj references tests/Shared/Shared.csproj" }));
    }

    /// <summary>The test projects and support projects under tests/, read.</summary>
    private static IEnumerable<ProjectFiles> ReadTestsFolder(string root) =>
        ProjectFiles.ReadAll(Path.Combine(root, "tests"));

    /// <summary>Each test project that references a test project, as "project references project".</summary>
    private static List<string> FindTestProjectsReferencingTestProjects(string root)
    {
        var testProjects = ReadTestsFolder(root).Where(project => project.IsTestProject()).ToList();
        var testPaths = testProjects.Select(project => project.FullPath).ToHashSet();

        return testProjects
            .SelectMany(project => project.ReferencedPaths().Where(testPaths.Contains)
                .Select(target => $"{Relative(root, project.FullPath)} references {Relative(root, target)}"))
            .Order().ToList();
    }

    /// <summary>Each support project in tests/ that doesn't set IsTestProject to false.</summary>
    private static List<string> FindSupportProjectsNotMarked(string root) =>
        FindSupportProjects(root).Where(project => !project.SetsIsTestProjectToFalse())
            .Select(project => Relative(root, project.FullPath)).Order().ToList();

    /// <summary>Each support project in tests/ with a C# file that holds a [Test] or a [TestCase].</summary>
    private static List<string> FindSupportProjectsHoldingTests(string root) =>
        FindSupportProjects(root).Where(project => HoldsATest(project.Folder))
            .Select(project => Relative(root, project.FullPath)).Order().ToList();

    /// <summary>Each project in src/ that references a support project, as "project references project".</summary>
    private static List<string> FindSourceProjectsReferencingSupport(string root)
    {
        var supportPaths = FindSupportProjects(root).Select(project => project.FullPath).ToHashSet();

        return ProjectFiles.ReadAll(Path.Combine(root, "src"))
            .SelectMany(project => project.ReferencedPaths().Where(supportPaths.Contains)
                .Select(target => $"{Relative(root, project.FullPath)} references {Relative(root, target)}"))
            .Order().ToList();
    }

    /// <summary>The projects in tests/ that are no test project: support libraries and a test's own program.</summary>
    private static IEnumerable<ProjectFiles> FindSupportProjects(string root) =>
        ReadTestsFolder(root).Where(project => !project.IsTestProject());

    /// <summary>Whether any C# file in the folder carries a test attribute.</summary>
    private static bool HoldsATest(string folder) =>
        RepositoryFiles.EnumerateFiles(folder, "*.cs").Any(file => TestAttribute().IsMatch(File.ReadAllText(file)));

    /// <summary>A path from the root, with forward slashes.</summary>
    private static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');

    /// <summary>A project's name, from its file.</summary>
    private static string Name(ProjectFiles project) => Path.GetFileNameWithoutExtension(project.FullPath);

    /// <summary>Writes a project file, and its folder, into the planted tree.</summary>
    private void Plant(string relativePath, string content)
    {
        string path = Path.Combine(_base, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    /// <summary>Plants a test project in tests/, referencing the named projects of tests/.</summary>
    private void PlantTestProject(string name, params string[] references) =>
        Plant($"tests/{name}/{name}.csproj", Project(
            """<PackageReference Include="Microsoft.NET.Test.Sdk" Version="1" />""",
            string.Concat(references.Select(other => Reference($"../{other}/{other}.csproj")))));

    /// <summary>Plants a project in tests/ that takes no test SDK, marked or not.</summary>
    private void PlantSupport(string name, bool marked) =>
        Plant($"tests/{name}/{name}.csproj", Project("", "", marked ? "<IsTestProject>false</IsTestProject>" : ""));

    /// <summary>A reference to a project, written the way Windows paths are in a project file.</summary>
    private static string Reference(string path) => $"""<ProjectReference Include="{path.Replace('/', '\\')}" />""";

    /// <summary>A project file with the given package lines, reference lines and property lines.</summary>
    private static string Project(string packages, string references, string properties = "") =>
        $"""
         <Project Sdk="Microsoft.NET.Sdk">
           <PropertyGroup>{properties}</PropertyGroup>
           <ItemGroup>{packages}{references}</ItemGroup>
         </Project>
         """;

    /// <summary>A [Test] or a [TestCase( attribute in source.</summary>
    [GeneratedRegex(@"\[(Test|TestCase)[\](]")]
    private static partial Regex TestAttribute();
}
