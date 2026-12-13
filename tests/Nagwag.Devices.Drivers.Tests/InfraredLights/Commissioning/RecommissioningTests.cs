using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Commissioning;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Commissioning;

/// <summary>
/// Recommissioning, a person's reset after they looked at the hardware: the old history kept in an audit file, a new
/// generation that clears every lockout, never the LEDs lit, and nothing written when the hardware isn't safe.
/// </summary>
public sealed class RecommissioningTests
{
    private const double Room = 25;
    private const double Hot = 80;

    private LightsBench _bench = null!;

    /// <summary>A fresh bench for each test.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new LightsBench();

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>
    /// A recommissioning clears each kind of lockout, in the running driver and for a new one, leaves the LEDs off,
    /// and keeps the old history whole in its audit file.
    /// </summary>
    [TestCase(ProtectionCause.InterruptedSession)]
    [TestCase(ProtectionCause.HistoryUnreadable)]
    [TestCase(ProtectionCause.RepeatedOverCurrent)]
    [TestCase(ProtectionCause.RepeatedHeat)]
    public async Task ARecommissioning_ClearsTheLockout(ProtectionCause cause)
    {
        var driver = await LockedOutAsync(cause);
        var before = await File.ReadAllBytesAsync(_bench.HistoryPath);

        var answer = await LightsBench.RecommissionAsync(driver);
        var next = await _bench.RestartAsync(driver);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Done));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(await File.ReadAllBytesAsync(Path.Combine(_bench.Folder, HistoryStore.AuditName(1))),
                Is.EqualTo(before));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.Recommissioned));
        });
    }

    /// <summary>
    /// Installation on a running driver, locked out for want of a history, clears it at once, LEDs dark, and is noted
    /// as an installation.
    /// </summary>
    [Test]
    public async Task InstallingOnARunningDriver_ClearsItAtOnce()
    {
        var driver = _bench.NewDriver();
        await driver.QualifyAsync(CancellationToken.None);

        var answer = await LightsBench.RecommissionAsync(driver);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Done));
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(_bench.Journal.Causes.Count(cause => cause == ProtectionCause.Installed), Is.EqualTo(1));
        });
    }

    /// <summary>
    /// Installation checks the hardware as recommissioning does: too hot, or drawing past the limit while off, it
    /// fails, writes nothing and leaves the lockout.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task InstallingOnUnsafeHardware_WritesNothing(bool hot)
    {
        var driver = _bench.NewDriver();
        await driver.QualifyAsync(CancellationToken.None);
        if (hot)
            _bench.Hardware.Warm(Hot);
        else
            _bench.Hardware.Leak(_bench.Hardware.Limits.CurrentLimitAmps * 2);

        var answer = await LightsBench.RecommissionAsync(driver);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Failed));
            Assert.That(Directory.EnumerateFileSystemEntries(_bench.Folder), Is.Empty);
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.ProtectionLockout));
        });
    }

    /// <summary>With no folder named, installation fails, writes nothing and throws nothing.</summary>
    [Test]
    public async Task InstallingWithNoFolderNamed_Fails()
    {
        var location = new HistoryLocation("", _bench.Platform.CreateWriter);
        await using var driver = new InfraredLightsDriver(_bench.Hardware, location, _bench.Journal, _bench.Time);
        await driver.QualifyAsync(CancellationToken.None);

        var answer = await LightsBench.RecommissionAsync(driver);

        Assert.Multiple(() =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Failed));
            Assert.That(Directory.EnumerateFileSystemEntries(_bench.Folder), Is.Empty);
        });
    }

    /// <summary>The running driver is clear at once, and may switch the lights on.</summary>
    [Test]
    public async Task TheRunningDriver_IsClearAtOnce()
    {
        var driver = await LockedOutAsync(ProtectionCause.InterruptedSession);

        await LightsBench.RecommissionAsync(driver);
        await driver.TurnOnAsync(CancellationToken.None);

        Assert.That(_bench.Hardware.IsLit, Is.True);
    }

    /// <summary>
    /// A recommissioning that succeeds after lights found lit while off were inhibited still leaves them locked out,
    /// since only a restart clears the inhibit.
    /// </summary>
    [Test]
    public async Task ARecommissioningAfterAnInhibit_StillShowsALockout()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        await driver.TurnOffAsync(CancellationToken.None);
        _bench.Hardware.StickOn();
        await _bench.PassAsync();
        _bench.Settle();
        Assert.That(_bench.Hardware.IsInhibited, Is.True);

        var answer = await LightsBench.RecommissionAsync(driver);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Done));
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
        });
    }

    /// <summary>
    /// A recommissioning leaves the current unmeasured as it found it, so on is still refused for bad readings, the
    /// LEDs dark, until the next pass reads the current and the lights are ok again.
    /// </summary>
    [Test]
    public async Task ARecommissioning_LeavesTheCurrentUnmeasured_UntilTheNextPass()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        _bench.Hardware.StopMeasuringCurrent();
        await _bench.PassAsync();
        Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(BadReadings()));

        // The held pass reads the current still unmeasured; the read held next is recommissioning's own, which
        // measures it again.
        _bench.Settle();
        var recommissioningRead = _bench.Hardware.Hold(LightsCall.Read);
        var recommissioning = LightsBench.RecommissionAsync(driver);
        await recommissioningRead.Reached.WaitAsync(LightsBench.Wait);
        _bench.Hardware.MeasureCurrentAgain();
        recommissioningRead.Release();
        var answer = await recommissioning.WaitAsync(LightsBench.Wait);
        var afterRecommissioning = await LightsBench.HealthOf(driver);
        var on = () => driver.TurnOnAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Done));
            Assert.That(afterRecommissioning, Is.EqualTo(BadReadings()));
            Assert.That(on, Throws.TypeOf<PartFailedException>()
                .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.BadReadings));
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });

        await _bench.PassAsync();
        var afterPass = await LightsBench.HealthOf(driver);
        _bench.Settle();
        await driver.TurnOnAsync(CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(afterPass, Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_bench.Hardware.IsLit, Is.True);
        });
    }

    /// <summary>Hardware that isn't safe is refused, the lockout kept, and nothing is written.</summary>
    [Test]
    public async Task UnsafeHardware_IsRefused_AndNothingIsWritten()
    {
        var driver = await LockedOutAsync(ProtectionCause.InterruptedSession);
        var before = _bench.FolderBytes();
        _bench.Hardware.Warm(Hot);

        var answer = await LightsBench.RecommissionAsync(driver);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Failed));
            Assert.That(_bench.FolderBytes(), Is.EqualTo(before));
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.RecommissioningFailed));
        });
    }

    /// <summary>An audit save that fails, at any stage, makes no save of the history.</summary>
    [TestCase(FolderCall.CreateTemporary)]
    [TestCase(FolderCall.Write)]
    [TestCase(FolderCall.SyncFile)]
    [TestCase(FolderCall.Rename)]
    [TestCase(FolderCall.SyncFolder)]
    public async Task AFailedAuditSave_MakesNoHistorySave(FolderCall stage)
    {
        var driver = await LockedOutAsync(ProtectionCause.InterruptedSession);
        var history = await File.ReadAllBytesAsync(_bench.HistoryPath);
        _bench.Platform.FailAt(stage);

        var answer = await LightsBench.RecommissionAsync(driver);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Failed));
            Assert.That(await File.ReadAllBytesAsync(_bench.HistoryPath), Is.EqualTo(history));
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
        });
    }

    /// <summary>A new generation whose save fails before its rename leaves the lockout, now and after.</summary>
    [Test]
    public async Task AFailedNewGenerationSave_LeavesTheLockout()
    {
        var driver = await LockedOutAsync(ProtectionCause.InterruptedSession);
        _bench.Platform.FailAt(FolderCall.Rename, 2);

        var answer = await LightsBench.RecommissionAsync(driver);
        var next = await _bench.RestartAsync(driver);

        Assert.Multiple(async () =>
        {
            Assert.That(answer, Is.EqualTo(RecommissioningAnswer.Failed));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
        });
    }

    /// <summary>
    /// A folder holding only an audit file is no history and a lockout, and recommissioning it is never an
    /// installation: the generation goes on from the audit's.
    /// </summary>
    [Test]
    public async Task AFolderWithOnlyAnAuditFile_IsNoHistory_AndNeverAnInstallation()
    {
        var driver = await LockedOutAsync(ProtectionCause.InterruptedSession);
        await LightsBench.RecommissionAsync(driver);
        File.Delete(_bench.HistoryPath);
        File.Delete(_bench.CommitPath);

        var next = await _bench.RestartAsync(driver);
        var locked = await LightsBench.HealthOf(next);
        await LightsBench.RecommissionAsync(next);

        Assert.Multiple(() =>
        {
            Assert.That(locked, Is.EqualTo(Locked()));
            Assert.That(_bench.SavedHistory().Generation, Is.EqualTo(3));
        });
    }

    /// <summary>A whole, valid history of an older generation than the record names is a lockout.</summary>
    [Test]
    public async Task AnOlderGenerationsHistory_IsALockout()
    {
        var driver = await LockedOutAsync(ProtectionCause.InterruptedSession);
        await LightsBench.RecommissionAsync(driver);
        File.Copy(Path.Combine(_bench.Folder, HistoryStore.AuditName(1)), _bench.HistoryPath, overwrite: true);

        var next = await _bench.RestartAsync(driver);

        Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
    }

    /// <summary>Recommissioning waits for the driver's turn, so its saves never overlap another save.</summary>
    [Test]
    public async Task Recommissioning_WaitsForTheDriversTurn()
    {
        var driver = await LockedOutAsync(ProtectionCause.InterruptedSession);
        await _bench.PassAsync();

        var recommissioning = LightsBench.RecommissionAsync(driver);
        var waited = !recommissioning.IsCompleted;
        _bench.Settle();

        Assert.Multiple(async () =>
        {
            Assert.That(waited, Is.True);
            Assert.That(await recommissioning.WaitAsync(LightsBench.Wait), Is.EqualTo(RecommissioningAnswer.Done));
        });
    }

    /// <summary>A qualified driver locked out for this cause, made the way the lights would come to it.</summary>
    private async Task<InfraredLightsDriver> LockedOutAsync(ProtectionCause cause)
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        switch (cause)
        {
            case ProtectionCause.InterruptedSession:
                await driver.TurnOnAsync(CancellationToken.None);
                driver = await _bench.RestartAsync(driver);
                break;
            case ProtectionCause.HistoryUnreadable:
                await File.WriteAllTextAsync(_bench.HistoryPath, "not a history");
                driver = await _bench.RestartAsync(driver);
                break;
            default:
                driver = await TripUntilLockedAsync(driver, cause);
                break;
        }

        Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
        return driver;
    }

    /// <summary>
    /// Trips the lights by over-current or heat until the window's last trip locks them out, restarting after each
    /// over-current, which only a qualification clears; answers the driver left running.
    /// </summary>
    private async Task<InfraredLightsDriver> TripUntilLockedAsync(InfraredLightsDriver driver, ProtectionCause cause)
    {
        for (var trip = 0; trip < _bench.Hardware.Limits.TripsToLockout; trip++)
        {
            _bench.Settle();
            if (trip > 0 && cause == ProtectionCause.RepeatedOverCurrent)
                driver = await _bench.RestartAsync(driver);
            await driver.TurnOnAsync(CancellationToken.None);
            if (cause == ProtectionCause.RepeatedOverCurrent)
                _bench.Hardware.Draw(2.0);
            else
                _bench.Hardware.Warm(Hot);
            await _bench.PassAsync();
            _bench.Hardware.Draw(0.5);
            _bench.Hardware.Warm(Room);
            await _bench.PassAsync(HoldPasses());
        }

        _bench.Settle();
        return driver;
    }

    /// <summary>How many passes a cool board takes to clear: the hold, and the pass that starts it.</summary>
    private int HoldPasses() =>
        (int)(_bench.Hardware.Limits.ClearingHold / _bench.Hardware.Limits.SamplingPeriod) + 1;

    /// <summary>The lights' health while locked out.</summary>
    private static PartHealth Locked() =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.ProtectionLockout);

    /// <summary>The lights' health while their current isn't measured.</summary>
    private static PartHealth BadReadings() =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.BadReadings);
}
