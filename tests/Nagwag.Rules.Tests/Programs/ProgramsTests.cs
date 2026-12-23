namespace Nagwag.Rules.Tests.Programs;

/// <summary>
/// Keeps the five programs said the same way in <c>hosts.md</c> and <c>repo-map.md</c>, each one a project in src/,
/// and every project that starts as a program one of the five, bar the two console tools. Each rule is proved on a
/// planted tree that breaks only it.
/// </summary>
public sealed class ProgramsTests
{
    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>The five programs are the same in both files and in src/; a failure names each fault.</summary>
    [Test]
    public void ThePrograms_AreTheSameEverywhere() =>
        Assert.That(ProgramScan.FindProblems(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>Both files name at least the five programs, so the check can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_ReadsTheFivePrograms()
    {
        string root = RepositoryFiles.FindRoot();

        Assert.Multiple(() =>
        {
            Assert.That(ProgramNames.FromHosts(root), Has.Count.GreaterThanOrEqualTo(5));
            Assert.That(ProgramNames.FromRepoMap(root)?.Count, Is.GreaterThanOrEqualTo(5));
        });
    }

    /// <summary>Two programs written as a brace group in hosts.md and in a sentence in repo-map.md pass.</summary>
    [Test]
    public void AGoodTree_Passes()
    {
        PlantRules("\"src/Nagwag.{A,B}/**\"", "`Nagwag.A` and `Nagwag.B`");
        PlantProject("Nagwag.A", "Microsoft.NET.Sdk", "Exe");
        PlantProject("Nagwag.B", "Microsoft.NET.Sdk.Web", null);

        Assert.That(ProgramScan.FindProblems(_base), Is.Empty);
    }

    /// <summary>A name only hosts.md has is named, and nothing else is wrong.</summary>
    [Test]
    public void ANameOnlyInHosts_IsNamed()
    {
        PlantRules("\"src/Nagwag.{A,B}/**\"", "`Nagwag.A`");
        PlantProject("Nagwag.A", "Microsoft.NET.Sdk", "Exe");
        PlantProject("Nagwag.B", "Microsoft.NET.Sdk", "Exe");

        Assert.That(ProgramScan.FindProblems(_base),
            Is.EqualTo(new[] { "hosts.md names Nagwag.B, which repo-map.md does not name as a program" }));
    }

    /// <summary>A name only repo-map.md has is named, and nothing else is wrong.</summary>
    [Test]
    public void ANameOnlyInRepoMap_IsNamed()
    {
        PlantRules("\"src/Nagwag.A/**\"", "`Nagwag.A` and `Nagwag.B`");
        PlantProject("Nagwag.A", "Microsoft.NET.Sdk", "Exe");
        PlantProject("Nagwag.B", "Microsoft.NET.Sdk", "Exe");

        Assert.That(ProgramScan.FindProblems(_base),
            Is.EqualTo(new[] { "repo-map.md names Nagwag.B as a program, which hosts.md does not name" }));
    }

    /// <summary>A repo-map.md without its sentence is named, and nothing else is wrong.</summary>
    [Test]
    public void ARepoMapWithoutItsSentence_IsNamed()
    {
        PlantRules("\"src/Nagwag.A/**\"", null);
        PlantProject("Nagwag.A", "Microsoft.NET.Sdk", "Exe");

        Assert.That(ProgramScan.FindProblems(_base),
            Is.EqualTo(new[]
            {
                "repo-map.md has no sentence starting \"Five of the projects are programs that start on a machine:\""
            }));
    }

    /// <summary>A program named in both files with no project in src/ is named.</summary>
    [Test]
    public void AProgramWithNoProject_IsNamed()
    {
        PlantRules("\"src/Nagwag.A/**\"", "`Nagwag.A`");

        Assert.That(ProgramScan.FindProblems(_base),
            Is.EqualTo(new[] { "Nagwag.A: no src/Nagwag.A/Nagwag.A.csproj" }));
    }

    /// <summary>
    /// A project that starts as a program and is on neither list is named, whatever the case of its Exe or WinExe, and
    /// so is a third console tool.
    /// </summary>
    [Test]
    [TestCase("Nagwag.Z", "Exe")]
    [TestCase("Nagwag.Z", "winexe")]
    [TestCase("Nagwag.Bench.Other", "Exe")]
    public void AnUnnamedRunnableProject_IsNamed(string name, string outputType)
    {
        PlantRules("\"src/Nagwag.A/**\"", "`Nagwag.A`");
        PlantProject("Nagwag.A", "Microsoft.NET.Sdk", "Exe");
        PlantProject(name, "Microsoft.NET.Sdk", outputType);

        Assert.That(ProgramScan.FindProblems(_base),
            Is.EqualTo(new[] { $"src/{name}/{name}.csproj: starts as a program but is not one of the five" }));
    }

    /// <summary>A web project on neither list is named, and so is a console tool that became one.</summary>
    [Test]
    [TestCase("Nagwag.Z")]
    [TestCase("Nagwag.Bench.Cli")]
    [TestCase("Nagwag.DocDiagrams")]
    public void AnUnnamedWebProject_IsNamed(string name)
    {
        PlantRules("\"src/Nagwag.A/**\"", "`Nagwag.A`");
        PlantProject("Nagwag.A", "Microsoft.NET.Sdk", "Exe");
        PlantProject(name, "Microsoft.NET.Sdk.Web", null);

        Assert.That(ProgramScan.FindProblems(_base),
            Is.EqualTo(new[] { $"src/{name}/{name}.csproj: starts as a program but is not one of the five" }));
    }

    /// <summary>The two console tools start by hand and are no programs, so they pass unnamed.</summary>
    [Test]
    public void TheTwoConsoleTools_Pass()
    {
        PlantRules("\"src/Nagwag.A/**\"", "`Nagwag.A`");
        PlantProject("Nagwag.A", "Microsoft.NET.Sdk", "Exe");
        PlantProject("Nagwag.Bench.Cli", "Microsoft.NET.Sdk", "Exe");
        PlantProject("Nagwag.DocDiagrams", "Microsoft.NET.Sdk", "Exe");

        Assert.That(ProgramScan.FindProblems(_base), Is.Empty);
    }

    /// <summary>A library is no program, and passes unnamed.</summary>
    [Test]
    public void ALibrary_Passes()
    {
        PlantRules("\"src/Nagwag.A/**\"", "`Nagwag.A`");
        PlantProject("Nagwag.A", "Microsoft.NET.Sdk", "Exe");
        PlantProject("Nagwag.Lib", "Microsoft.NET.Sdk", null);

        Assert.That(ProgramScan.FindProblems(_base), Is.Empty);
    }

    /// <summary>Writes hosts.md with these paths, and repo-map.md with this list of names or no sentence.</summary>
    private void PlantRules(string hostsPaths, string? mappedNames)
    {
        Plant(".claude/rules/hosts.md", $"---\npaths: [{hostsPaths}]\n---\n\n# Programs\n");
        string sentence = mappedNames is null
            ? "No such sentence here."
            : $"Five of the projects are programs that start on a machine: {mappedNames}. The rules are in hosts.md.";
        Plant(".claude/rules/repo-map.md", $"# Where things are\n\n{sentence}\n");
    }

    /// <summary>Writes a project file in src/ with this SDK and, when given, this output type.</summary>
    private void PlantProject(string name, string sdk, string? outputType)
    {
        string properties = outputType is null ? "" : $"<OutputType>{outputType}</OutputType>";
        string project = $"<Project Sdk=\"{sdk}\"><PropertyGroup>{properties}</PropertyGroup></Project>";
        Plant($"src/{name}/{name}.csproj", project);
    }

    /// <summary>Writes a file at this path, from the planted repository's root.</summary>
    private void Plant(string path, string text)
    {
        string file = Path.Combine(_base, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
