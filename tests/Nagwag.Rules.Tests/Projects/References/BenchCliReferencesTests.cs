namespace Nagwag.Rules.Tests.Projects.References;

/// <summary>
/// Keeps the bench's command line a caller of the device service and nothing more: of our projects it reaches the
/// contract, the watch pack, the pictures that pack draws on, the spotter that finds people on a photo, and the storage
/// alone, so it can run no device and switch no siren.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class BenchCliReferencesTests
{
    private const string BenchCli = "Nagwag.Bench.Cli";
    private const string Contract = "Nagwag.Devices.Contract";
    private const string Pack = "Nagwag.Packs.Watch";
    private const string Pictures = "Nagwag.Pictures";
    private const string Spotter = "Nagwag.Spotter.RfDetr";
    private const string Storage = "Nagwag.Storage";

    /// <summary>Projects it must never reach: those that run a device, play one or sound the siren.</summary>
    private static readonly string[] Refused =
        ["Nagwag.Devices.Drivers", "Nagwag.Devices.Emulators", "Nagwag.Devices.Service", "Nagwag.SirenBoard"];

    private string _base = "";

    /// <summary>A temporary folder for a planted tree, taken away after each test.</summary>
    [SetUp]
    public void MakeTheBase() => _base = TemporaryFolder.Make();

    /// <summary>Takes the planted tree away, when a test made one.</summary>
    [TearDown]
    public void DeleteTheBase() => TemporaryFolder.Remove(_base);

    /// <summary>
    /// The contract, the watch pack with the drawing it uses, the spotter and the storage are the only projects of ours
    /// the command line reaches; a failure names any other.
    /// </summary>
    [Test]
    public void TheBenchCli_ReachesTheContractThePackTheSpotterAndTheStorageAlone() =>
        Assert.That(FindReached(RepositoryFiles.FindRoot()),
            Is.EquivalentTo(new[] { Contract, Pack, Pictures, Spotter, Storage }));

    /// <summary>A project referenced beside those is found.</summary>
    [Test]
    [TestCaseSource(nameof(Refused))]
    public void AProjectBesideThem_IsFound(string refused)
    {
        PlantProject(Contract);
        PlantProject(Pack, Contract);
        PlantProject(refused);
        PlantProject(BenchCli, Contract, Pack, refused);

        Assert.That(FindReached(_base), Is.EquivalentTo(new[] { Contract, Pack, refused }));
    }

    /// <summary>A project reached only through the pack is found, since its code comes along.</summary>
    [Test]
    [TestCaseSource(nameof(Refused))]
    public void AProjectThroughThePack_IsFound(string refused)
    {
        PlantProject(Contract);
        PlantProject(refused);
        PlantProject(Pack, Contract, refused);
        PlantProject(BenchCli, Contract, Pack);

        Assert.That(FindReached(_base), Is.EquivalentTo(new[] { Contract, Pack, refused }));
    }

    /// <summary>Our projects the command line references, straight or through another.</summary>
    private static HashSet<string> FindReached(string root) => ProjectReach.Of(root, BenchCli);

    /// <summary>Writes a project in src/ of the planted tree that references these others beside it.</summary>
    private void PlantProject(string name, params string[] references) =>
        ProjectReach.Plant(_base, name, references);
}
