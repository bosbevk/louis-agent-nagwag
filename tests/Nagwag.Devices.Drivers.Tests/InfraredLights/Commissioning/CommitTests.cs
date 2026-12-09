using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Commissioning;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Commissioning;

/// <summary>
/// Recommissioning's commit: the record saved pending before the new history and committed after it, so a failure at
/// any instant leaves a start locked out, recommissioning unconfirmed, unless the commit was durable; and three
/// honest answers.
/// </summary>
public sealed class CommitTests
{
    // Recommissioning's saves, in order: the audit, the pending record, the new history, the committed record.
    private const int PendingSave = 2;
    private const int HistorySave = 3;
    private const int CommittedSave = 4;

    private static readonly FolderCall[] Stages =
        [FolderCall.CreateTemporary, FolderCall.Write, FolderCall.SyncFile, FolderCall.Rename, FolderCall.SyncFolder];

    private LightsBench _bench = null!;
    private InfraredLightsDriver _driver = null!;

    /// <summary>A fresh bench, and a driver locked out by an interrupted session, for each test.</summary>
    [SetUp]
    public async Task MakeTheBench()
    {
        _bench = new LightsBench();
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        _driver = await _bench.RestartAsync(driver);
    }

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>A failed pending record, at any stage, leaves the history and the lockout as they were.</summary>
    [TestCaseSource(nameof(Stages))]
    public async Task AFailedPendingSave_LeavesEverythingAsItWas(FolderCall stage)
    {
        var history = await File.ReadAllBytesAsync(_bench.HistoryPath);
        _bench.Platform.FailAt(stage, PendingSave);

        var answer = await LightsBench.RecommissionAsync(_driver);
        var next = await _bench.RestartAsync(_driver);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Failed));
            Assert.That(await File.ReadAllBytesAsync(_bench.HistoryPath), Is.EqualTo(history));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
        });
    }

    /// <summary>
    /// A new generation whose save fails at any stage, its folder sync included, keeps the lockout, and a new driver
    /// is locked out, recommissioning unconfirmed, whichever history it finds.
    /// </summary>
    [TestCaseSource(nameof(StagesWithAndWithoutACut))]
    public async Task AFailedHistorySave_IsALockout_RecommissioningUnconfirmed(FolderCall stage, bool powerCut)
    {
        _bench.Platform.FailAt(stage, HistorySave);

        var answer = await LightsBench.RecommissionAsync(_driver);
        var held = await LightsBench.HealthOf(_driver);
        if (powerCut)
            _bench.Platform.CutPower();
        var next = await _bench.RestartAsync(_driver);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Failed));
            Assert.That(held, Is.EqualTo(Locked()));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
            Assert.That(_bench.Journal.Causes.Last(), Is.EqualTo(ProtectionCause.RecommissioningUnconfirmed));
        });
    }

    /// <summary>A committed record failing before its rename answers failed, and a new driver is locked.</summary>
    [Test]
    public async Task ACommittedSaveFailingBeforeItsRename_IsALockout()
    {
        _bench.Platform.FailAt(FolderCall.Rename, CommittedSave);

        var answer = await LightsBench.RecommissionAsync(_driver);
        var next = await _bench.RestartAsync(_driver);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Failed));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
        });
    }

    /// <summary>
    /// The committed record's folder sync failing answers uncertain, the lockout kept and the next start to decide:
    /// read back as pending it is a lockout; read back as committed the new history was durable, and the lights are
    /// eligible, never on.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ACommittedSaveFailingAtItsSync_IsUncertain_AndTheStartDecides(bool powerCut)
    {
        _bench.Platform.FailAt(FolderCall.SyncFolder, CommittedSave);

        var answer = await LightsBench.RecommissionAsync(_driver);
        var held = await LightsBench.HealthOf(_driver);
        if (powerCut)
            _bench.Platform.CutPower();
        var next = await _bench.RestartAsync(_driver);

        var decided = powerCut ? Locked() : PartHealth.Ok(DevicePart.InfraredLights);
        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Uncertain));
            Assert.That(held, Is.EqualTo(Locked()));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.RecommissioningUncertain));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(decided));
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// A power cut between any two of the four saves, the fake failing the next one, leaves a new driver locked out,
    /// since the commit was never durable.
    /// </summary>
    [TestCase(PendingSave)]
    [TestCase(HistorySave)]
    [TestCase(CommittedSave)]
    public async Task ACutBeforeASave_LeavesALockout(int save)
    {
        _bench.Platform.FailAt(FolderCall.CreateTemporary, save);

        var answer = await LightsBench.RecommissionAsync(_driver);
        _bench.Platform.CutPower();
        var next = await _bench.RestartAsync(_driver);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Failed));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
        });
    }

    /// <summary>Each stage of a save, without and with a power cut after it.</summary>
    private static IEnumerable<TestCaseData> StagesWithAndWithoutACut() =>
        Stages.SelectMany(stage => new[] { new TestCaseData(stage, false), new TestCaseData(stage, true) });

    /// <summary>The lights' health while locked out.</summary>
    private static PartHealth Locked() =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.ProtectionLockout);
}
