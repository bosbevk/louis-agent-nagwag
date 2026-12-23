namespace Nagwag.Rules.Tests.Projects.References;

/// <summary>
/// Keeps the bench's command line a caller of the device service and nothing more: no project it references, straight
/// or through another, is the service, the drivers or the pretend devices.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class BenchCliReferencesTests
{
    private const string BenchCli = "Nagwag.Bench.Cli";
    private const string Contract = "Nagwag.Devices.Contract";
    private const string Library = "Nagwag.Library";

    /// <summary>The projects that run a device, or play one.</summary>
    private static readonly string[] DeviceProjects =
        ["Nagwag.Devices.Drivers", "Nagwag.Devices.Emulators", "Nagwag.Devices.Service"];

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>The command line references none of the device projects; a failure names each it does.</summary>
    [Test]
    public void TheBenchCli_ReferencesNoDeviceProject() =>
        Assert.That(FindDeviceProjects(RepositoryFiles.FindRoot()), Is.Empty);

    /// <summary>The scan reads the command line's real references, so it can't pass by reading nothing.</summary>
    [Test]
    public void TheScan_ReadsTheBenchClisReferences() =>
        Assert.That(ReferencesOf(ProjectPath(RepositoryFiles.FindRoot(), BenchCli)), Does.Contain(Contract));

    /// <summary>A reference to a device project is named, and the contract beside it isn't.</summary>
    [Test]
    [TestCaseSource(nameof(DeviceProjects))]
    public void AReferenceToADeviceProject_IsNamed(string deviceProject)
    {
        PlantProject(Contract);
        PlantProject(deviceProject);
        PlantProject(BenchCli, Contract, deviceProject);

        Assert.That(FindDeviceProjects(_base), Is.EqualTo(new[] { deviceProject }));
    }

    /// <summary>A device project reached through another project is named, since its code comes along.</summary>
    [Test]
    [TestCaseSource(nameof(DeviceProjects))]
    public void ADeviceProjectThroughAnother_IsNamed(string deviceProject)
    {
        PlantProject(deviceProject);
        PlantProject(Library, deviceProject);
        PlantProject(BenchCli, Library);

        Assert.That(FindDeviceProjects(_base), Is.EqualTo(new[] { deviceProject }));
    }

    /// <summary>The device projects the command line references, straight or through another project.</summary>
    private static IEnumerable<string> FindDeviceProjects(string root) =>
        ReferencesOf(ProjectPath(root, BenchCli)).Intersect(DeviceProjects);

    /// <summary>The names of the projects this one references, and of those they reference in turn.</summary>
    private static IEnumerable<string> ReferencesOf(string projectPath) =>
        ProjectFile.Read(projectPath).ReferencedPaths()
            .SelectMany(path => ReferencesOf(path).Prepend(Path.GetFileNameWithoutExtension(path)));

    /// <summary>Where a project in src/ keeps its file.</summary>
    private static string ProjectPath(string root, string name) =>
        Path.Combine(root, RepositoryFiles.SourceFolder, name, $"{name}.csproj");

    /// <summary>Writes a project in src/ that references these others beside it.</summary>
    private void PlantProject(string name, params string[] references)
    {
        string path = ProjectPath(_base, name);
        var items = references.Select(other => $"<ProjectReference Include=\"..\\{other}\\{other}.csproj\" />");

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path,
            $"<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup>{string.Concat(items)}</ItemGroup></Project>");
    }
}
