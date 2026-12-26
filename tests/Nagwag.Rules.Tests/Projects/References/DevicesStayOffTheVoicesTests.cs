namespace Nagwag.Rules.Tests.Projects.References;

/// <summary>
/// Keeps every device's project away from the pack that makes speech, since a voice provider's key stays on the main
/// computer and is never on a camera. The projects are found by their names, so a new one is held too.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0021-speech-is-made-on-the-main-computer.md">decision record 0021: speech is made on the main computer and sent as finished sound</seealso>
public sealed class DevicesStayOffTheVoicesTests
{
    private const string Voices = "Nagwag.Packs.Watch";
    private const string Contract = "Nagwag.Devices.Contract";
    private const string Service = "Nagwag.Devices.Service";
    private const string Library = "Nagwag.Library";

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>No device's project reaches the voices; a failure names each one that does.</summary>
    [Test]
    public void NoDevicesProject_ReachesTheVoices()
    {
        string root = RepositoryFiles.FindRoot();

        Assert.That(FindDevices(root), Is.Not.Empty, "there is no device's project to look at");
        Assert.That(FindReaching(root), Is.Empty);
    }

    /// <summary>A device's project that references the voices is named, and one beside it that doesn't isn't.</summary>
    [Test]
    public void AStraightReference_IsNamed()
    {
        ProjectReach.Plant(_base, Voices);
        ProjectReach.Plant(_base, Contract);
        ProjectReach.Plant(_base, Service, Contract, Voices);

        Assert.That(FindReaching(_base), Is.EqualTo(new[] { Service }));
    }

    /// <summary>One that reaches the voices through another project is named, since their code comes along.</summary>
    [Test]
    public void AReferenceThroughAnother_IsNamed()
    {
        ProjectReach.Plant(_base, Voices);
        ProjectReach.Plant(_base, Library, Voices);
        ProjectReach.Plant(_base, Service, Library);

        Assert.That(FindReaching(_base), Is.EqualTo(new[] { Service }));
    }

    /// <summary>A device's project nobody has heard of yet is held like the others.</summary>
    [Test]
    public void ANewDevicesProject_IsHeldToo()
    {
        const string newOne = "Nagwag.Devices.Doorbell";
        ProjectReach.Plant(_base, Voices);
        ProjectReach.Plant(_base, newOne, Voices);

        Assert.That(FindReaching(_base), Is.EqualTo(new[] { newOne }));
    }

    /// <summary>The devices' projects that reach the voices, by name.</summary>
    private static IEnumerable<string> FindReaching(string root) =>
        FindDevices(root).Where(device => ProjectReach.Of(root, device).Contains(Voices));

    /// <summary>Every device's project in src/, by its name.</summary>
    private static IEnumerable<string> FindDevices(string root) =>
        RepositoryFiles.EnumerateFiles(Path.Combine(root, RepositoryFiles.SourceFolder), "Nagwag.Devices.*.csproj")
            .Select(file => Path.GetFileNameWithoutExtension(file));
}
