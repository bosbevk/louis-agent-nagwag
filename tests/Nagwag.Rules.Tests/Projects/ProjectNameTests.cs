namespace Nagwag.Rules.Tests.Projects;

/// <summary>
/// Keeps each project named for its namespace: its file sits in a folder of the same name, the name starts
/// <c>Nagwag.</c>, and a <c>RootNamespace</c>, when one is set, is that name.
/// </summary>
public sealed class ProjectNameTests
{
    private const string Prefix = "Nagwag.";

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>Every project in src/ and tests/ is named for its namespace; a failure names each fault.</summary>
    [Test]
    public void EveryProject_IsNamedForItsNamespace()
    {
        var problems = FindProblems(RepositoryFiles.FindRoot());

        Assert.That(problems, Is.Empty);
    }

    /// <summary>The scan finds many projects, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_ReadsManyProjects()
    {
        var projects = ReadProjects(RepositoryFiles.FindRoot());

        Assert.That(projects.Count(), Is.GreaterThan(20));
    }

    /// <summary>A file named off its folder is named, and nothing else is wrong with it.</summary>
    [Test]
    public void AFileNamedOffItsFolder_IsNamed()
    {
        Plant("src/Nagwag.A/Nagwag.B.csproj", "");

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { "src/Nagwag.A/Nagwag.B.csproj: the file is not named for its folder, Nagwag.A" }));
    }

    /// <summary>A RootNamespace off the project's name is named, and nothing else is wrong with it.</summary>
    [Test]
    public void ARootNamespaceOffItsName_IsNamed()
    {
        Plant("src/Nagwag.C/Nagwag.C.csproj", "<RootNamespace>Nagwag.Other</RootNamespace>");

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { "src/Nagwag.C/Nagwag.C.csproj: RootNamespace Nagwag.Other is not Nagwag.C" }));
    }

    /// <summary>A name without the prefix is named, with or without a RootNamespace to match.</summary>
    [Test]
    [TestCase("src/Watcher/Watcher.csproj", "")]
    [TestCase("tests/Watcher.Tests/Watcher.Tests.csproj", "<RootNamespace>Watcher.Tests</RootNamespace>")]
    public void ANameWithoutThePrefix_IsNamed(string path, string properties)
    {
        Plant(path, properties);

        Assert.That(FindProblems(_base), Is.EqualTo(new[] { $"{path}: the name does not start with Nagwag." }));
    }

    /// <summary>A name that is only the prefix's word, with no dot, is named.</summary>
    [Test]
    public void ANameOfNagwagAlone_IsNamed()
    {
        Plant("src/Nagwag/Nagwag.csproj", "");

        Assert.That(FindProblems(_base),
            Is.EqualTo(new[] { "src/Nagwag/Nagwag.csproj: the name does not start with Nagwag." }));
    }

    /// <summary>A project named for its folder, with the prefix and a matching RootNamespace or none, passes.</summary>
    [Test]
    public void AGoodProject_Passes()
    {
        Plant("src/Nagwag.Good/Nagwag.Good.csproj", "<RootNamespace>Nagwag.Good</RootNamespace>");
        Plant("tests/Nagwag.Good.Tests/Nagwag.Good.Tests.csproj", "");

        Assert.That(FindProblems(_base), Is.Empty);
    }

    /// <summary>Each fault of each project in src/ and tests/, as its path and what is wrong.</summary>
    private static List<string> FindProblems(string root) =>
        ReadProjects(root)
            .Select(project => (Path: RepositoryFiles.PathFromRoot(root, project.FullPath), Project: project))
            .OrderBy(found => found.Path, StringComparer.Ordinal)
            .SelectMany(found => ProblemsOf(found.Path, found.Project))
            .ToList();

    /// <summary>What is wrong with one project's name, folder and RootNamespace, as its path and the fault.</summary>
    private static IEnumerable<string> ProblemsOf(string path, ProjectFile project)
    {
        string name = Path.GetFileNameWithoutExtension(project.FullPath);
        string folder = Path.GetFileName(project.Folder);

        if (name != folder)
            yield return $"{path}: the file is not named for its folder, {folder}";
        if (!name.StartsWith(Prefix, StringComparison.Ordinal))
            yield return $"{path}: the name does not start with {Prefix}";
        if (project.RootNamespace is { } rootNamespace && rootNamespace != name)
            yield return $"{path}: RootNamespace {rootNamespace} is not {name}";
    }

    /// <summary>Every project file in src/ and tests/.</summary>
    private static IEnumerable<ProjectFile> ReadProjects(string root) =>
        new[] { RepositoryFiles.SourceFolder, RepositoryFiles.TestsFolder }
            .Select(top => Path.Combine(root, top))
            .Where(Directory.Exists)
            .SelectMany(ProjectFile.ReadAll);

    /// <summary>Writes a project file with these properties, and its folder, into the planted tree.</summary>
    private void Plant(string relativePath, string properties)
    {
        string path = Path.Combine(_base, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"""
                                 <Project Sdk="Microsoft.NET.Sdk">
                                   <PropertyGroup>{properties}</PropertyGroup>
                                 </Project>
                                 """);
    }
}
