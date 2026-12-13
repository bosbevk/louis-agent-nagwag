using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Commissioning;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights;

/// <summary>
/// A driver qualifies against its history: with the output proved off first, a history that is missing, unreadable,
/// tampered with or not committed locks the lights out, and only installation ever makes one.
/// </summary>
public sealed class QualificationTests
{
    private LightsBench _bench = null!;

    /// <summary>A fresh bench for each test.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new LightsBench();

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>An installed history qualifies the lights as ok, named as the lights.</summary>
    [Test]
    public async Task AnInstalledHistory_QualifiesOk()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();

        Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
    }

    /// <summary>
    /// A start whose current isn't measured qualifies, but shows the lights bad readings at once, before any pass: on
    /// is refused with that reason, nothing is lit and no marker is saved.
    /// </summary>
    [Test]
    public async Task AStartWithTheCurrentUnmeasured_ShowsBadReadingsAtOnce()
    {
        await _bench.InstallAsync();
        _bench.Hardware.StopMeasuringCurrent();
        var driver = _bench.NewDriver();

        await driver.QualifyAsync(CancellationToken.None);
        var health = await LightsBench.HealthOf(driver);
        var on = () => driver.TurnOnAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(driver.IsQualified, Is.True);
            Assert.That(health, Is.EqualTo(BadReadings()));
            Assert.That(on, Throws.TypeOf<PartFailedException>()
                .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.BadReadings));
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(_bench.SavedHistory().MayBeOn, Is.False);
            Assert.That(_bench.Journal.Causes,
                Is.EqualTo(new[] { ProtectionCause.Installed, ProtectionCause.CurrentUnmeasured }));
        });
    }

    /// <summary>The same start with its current measured qualifies ok, and notes nothing of the current.</summary>
    [Test]
    public async Task AStartWithTheCurrentMeasured_QualifiesOk()
    {
        await _bench.InstallAsync();
        var driver = _bench.NewDriver();

        await driver.QualifyAsync(CancellationToken.None);

        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.CurrentUnmeasured));
        });
    }

    /// <summary>
    /// A lockout the history holds still shows above the current unmeasured, though the start noted the current.
    /// </summary>
    [Test]
    public async Task AHeldLockout_ShowsAboveTheCurrentUnmeasured()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        driver = await _bench.RestartAsync(driver);
        Assert.That(_bench.SavedHistory().Lockout, Is.EqualTo(ProtectionCause.InterruptedSession));
        await driver.DisposeAsync();
        _bench.Hardware.StopMeasuringCurrent();

        var next = _bench.NewDriver();
        await next.QualifyAsync(CancellationToken.None);

        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.CurrentUnmeasured));
        });
    }

    /// <summary>
    /// An output stuck on at the start fails qualification as a fault of the hardware, and the inhibit darkens it at
    /// once, with no loop to wait for.
    /// </summary>
    [Test]
    public async Task AnOutputStuckOnAtTheStart_IsInhibited()
    {
        await _bench.InstallAsync();
        _bench.Hardware.StickOn();
        var driver = _bench.NewDriver();

        var qualifying = () => driver.QualifyAsync(CancellationToken.None);

        Assert.Multiple(async () =>
        {
            Assert.That(qualifying, Throws.TypeOf<PartFailedException>()
                .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.HardwareFault));
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.HardwareFault));
        });
    }

    /// <summary>A read-back that fails at the start can't prove the lights dark, so the inhibit is asserted.</summary>
    [Test]
    public async Task AReadBackThatFailsAtTheStart_IsInhibited()
    {
        await _bench.InstallAsync();
        _bench.Hardware.Fail(LightsCall.ReadOutput);
        var driver = _bench.NewDriver();

        var qualifying = () => driver.QualifyAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(qualifying, Throws.TypeOf<PartFailedException>()
                .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
        });
    }

    /// <summary>
    /// With no history, the lights are locked out, the cause noted once, and the start makes no history of its own.
    /// </summary>
    [Test]
    public async Task AMissingHistory_IsAFullLockout_AndNoHistoryIsMade()
    {
        var driver = _bench.NewDriver();

        await driver.QualifyAsync(CancellationToken.None);

        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
            Assert.That(_bench.Journal.Causes, Is.EqualTo(new[] { ProtectionCause.HistoryUnreadable }));
            Assert.That(Directory.EnumerateFileSystemEntries(_bench.Folder), Is.Empty);
        });
    }

    /// <summary>A history that isn't even a history, written over the real one, locks the lights out.</summary>
    [Test]
    public async Task ACorruptHistory_IsAFullLockout()
    {
        await _bench.InstallAsync();
        await File.WriteAllTextAsync(_bench.HistoryPath, "not a history");
        var driver = _bench.NewDriver();

        await driver.QualifyAsync(CancellationToken.None);

        Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
    }

    /// <summary>A history whose checksum doesn't match its body locks the lights out.</summary>
    [Test]
    public async Task AHistoryWhoseChecksumDoesntMatch_IsAFullLockout()
    {
        await _bench.InstallAsync();
        await File.WriteAllTextAsync(_bench.HistoryPath, Tampered(await File.ReadAllTextAsync(_bench.HistoryPath)));
        var driver = _bench.NewDriver();

        await driver.QualifyAsync(CancellationToken.None);

        Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
    }

    /// <summary>A missing or unreadable commit record locks the lights out, whatever the history says.</summary>
    [TestCase("")]
    [TestCase("not a record")]
    public async Task AMissingOrUnreadableCommitRecord_IsAFullLockout(string record)
    {
        await _bench.InstallAsync();
        if (record.Length == 0)
            File.Delete(_bench.CommitPath);
        else
            await File.WriteAllTextAsync(_bench.CommitPath, record);
        var driver = _bench.NewDriver();

        await driver.QualifyAsync(CancellationToken.None);

        Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
    }

    /// <summary>
    /// An installation whose commit never reached the disk, its third save failed, leaves a pending record, and a
    /// start reads it as a lockout, cause recommissioning unconfirmed.
    /// </summary>
    [Test]
    public async Task APendingCommitRecord_IsAFullLockout()
    {
        _bench.Platform.FailAt(FolderCall.Rename, 3);
        var installer = _bench.NewDriver();
        var answer = await ((IRecommissions)installer).RecommissionAsync(CancellationToken.None);
        var driver = _bench.NewDriver();

        await driver.QualifyAsync(CancellationToken.None);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Failed));
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
            Assert.That(_bench.Journal.Causes, Is.EqualTo(new[]
            {
                ProtectionCause.RecommissioningFailed,
                ProtectionCause.RecommissioningUnconfirmed
            }));
        });
    }

    /// <summary>The output is switched off and proved dark before anything else, even if it was left lit.</summary>
    [Test]
    public async Task TheOutput_IsProvedOffFirst()
    {
        await _bench.InstallAsync();
        await _bench.Hardware.SwitchAsync(LightsOutput.On, CancellationToken.None);
        var driver = _bench.NewDriver();

        await driver.QualifyAsync(CancellationToken.None);

        Assert.That(_bench.Hardware.IsLit, Is.False);
    }

    /// <summary>
    /// A qualification whose token is cancelled before it ends leaves the driver unqualified, so its success counts
    /// for nothing.
    /// </summary>
    [Test]
    public async Task ACancelledQualification_LeavesItUnqualified()
    {
        await _bench.InstallAsync();
        var driver = _bench.NewDriver();
        using var stop = new CancellationTokenSource();
        var held = _bench.Hardware.Hold(LightsCall.ReadOutput);

        var qualifying = driver.QualifyAsync(stop.Token);
        await held.Reached.WaitAsync(LightsBench.Wait);
        await stop.CancelAsync();
        held.Release();

        Assert.Multiple(async () =>
        {
            Assert.That(async () => await qualifying.WaitAsync(LightsBench.Wait),
                Throws.InstanceOf<OperationCanceledException>());
            Assert.That(driver.IsQualified, Is.False);
            Assert.That((await LightsBench.HealthOf(driver)).Condition, Is.EqualTo(PartCondition.Unavailable));
        });
    }

    /// <summary>The health check answers from memory at once, while qualification holds the driver's turn.</summary>
    [Test]
    public async Task TheHealthCheck_AnswersWhileTheTurnIsHeld()
    {
        await _bench.InstallAsync();
        var driver = _bench.NewDriver();
        var held = _bench.Hardware.Hold(LightsCall.Switch);
        var qualifying = driver.QualifyAsync(CancellationToken.None);
        await held.Reached.WaitAsync(LightsBench.Wait);

        var health = await driver.CheckHealthAsync(CancellationToken.None).WaitAsync(LightsBench.Wait);

        held.Release();
        await qualifying.WaitAsync(LightsBench.Wait);
        Assert.That(health.Single().Part, Is.EqualTo(DevicePart.InfraredLights));
    }

    /// <summary>A journal that throws can't weaken protection: the lockout holds and the output stays dark.</summary>
    [Test]
    public async Task AJournalThatThrows_LeavesTheLockout()
    {
        _bench.Journal.Throws = true;
        var driver = _bench.NewDriver();

        await driver.QualifyAsync(CancellationToken.None);

        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>The lights' health while locked out.</summary>
    private static PartHealth Locked() =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.ProtectionLockout);

    /// <summary>The lights' health while their current isn't measured.</summary>
    private static PartHealth BadReadings() =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.BadReadings);

    /// <summary>The file with its checksum changed and its body left as it was.</summary>
    private static string Tampered(string sealedFile)
    {
        const string checksumKey = "\"sha256\":\"";
        var start = sealedFile.IndexOf(checksumKey, StringComparison.Ordinal) + checksumKey.Length;
        return $"{sealedFile[..start]}{new string('0', 64)}{sealedFile[(start + 64)..]}";
    }
}
