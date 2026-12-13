using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights;

/// <summary>
/// The write-ahead marker: saved before the lights go on and cleared only once they are proved off, so a start that
/// finds it set knows the lights may have been on, and locks them out.
/// </summary>
public sealed class MarkerTests
{
    private LightsBench _bench = null!;

    /// <summary>A fresh bench for each test.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new LightsBench();

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>On lights the LEDs, and off makes them dark again.</summary>
    [Test]
    public async Task OnAndOff_SwitchTheLights()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();

        await driver.TurnOnAsync(CancellationToken.None);
        var litWhileOn = _bench.Hardware.IsLit;
        await driver.TurnOffAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(litWhileOn, Is.True);
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>A clean off, saved, means no lockout at the next start.</summary>
    [Test]
    public async Task ACleanOffSaved_MeansNoLockoutAtTheNextStart()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        await driver.TurnOffAsync(CancellationToken.None);

        var next = await QualifiedAgainAsync();

        Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
    }

    /// <summary>
    /// A start that finds the marker set is a lockout, cause an interrupted session, never overheated, and it
    /// survives yet another start.
    /// </summary>
    [Test]
    public async Task AStartWithTheMarkerSet_IsAnInterruptedSession()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);

        var next = await QualifiedAgainAsync();
        var after = await QualifiedAgainAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
            Assert.That(await LightsBench.HealthOf(after), Is.EqualTo(Locked()));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.InterruptedSession));
        });
    }

    /// <summary>The lockout lies on the disk under its wire name, never the name the code gives it.</summary>
    [Test]
    public async Task TheSavedLockout_IsWrittenByItsWireName()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);

        await QualifiedAgainAsync();

        Assert.Multiple(() =>
        {
            Assert.That(_bench.HistoryText(), Does.Contain("interrupted_session"));
            Assert.That(_bench.HistoryText(), Does.Not.Contain(nameof(ProtectionCause.InterruptedSession)));
        });
    }

    /// <summary>A failed save of the marker never lights the LEDs, and on is refused as a lockout.</summary>
    [Test]
    public async Task AFailedSaveBeforeOn_NeverLightsTheLeds()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        _bench.Platform.FailAt(FolderCall.Rename);

        Assert.Multiple(async () =>
        {
            Assert.That(async () => await driver.TurnOnAsync(CancellationToken.None),
                Throws.TypeOf<PartFailedException>());
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
        });
    }

    /// <summary>
    /// An off that can't prove the output dark asserts the inhibit, so a stuck output goes dark anyway.
    /// </summary>
    [Test]
    public async Task AnOffThatCantProveDark_AssertsTheInhibit()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        _bench.Hardware.StickOn();

        var turningOff = () => driver.TurnOffAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(turningOff, Throws.TypeOf<PartFailedException>());
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// A failed save after off keeps the output off, the lights unavailable, and the marker set, so the next start is
    /// an interrupted session.
    /// </summary>
    [Test]
    public async Task AFailedSaveAfterOff_KeepsTheMarkerSet()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        _bench.Platform.FailAt(FolderCall.Rename);

        Assert.That(async () => await driver.TurnOffAsync(CancellationToken.None),
            Throws.TypeOf<PartFailedException>());
        var health = await LightsBench.HealthOf(driver);
        var next = await QualifiedAgainAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(health.Condition, Is.EqualTo(PartCondition.Unavailable));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
        });
    }

    /// <summary>
    /// A clean off whose folder sync failed, followed by a power cut, brings back the file before it, which still
    /// holds the marker: no file the save replaced is more permissive than the save.
    /// </summary>
    [Test]
    public async Task AnOlderFileBroughtBack_StillHoldsTheMarker()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        _bench.Platform.FailAt(FolderCall.SyncFolder);
        Assert.That(async () => await driver.TurnOffAsync(CancellationToken.None),
            Throws.TypeOf<PartFailedException>());

        _bench.Platform.CutPower();
        var next = await QualifiedAgainAsync();

        Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
    }

    /// <summary>Once the inhibit is asserted, on is refused and nothing lights.</summary>
    [Test]
    public async Task OnAfterTheInhibit_IsRefused()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();

        driver.AssertInhibit();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await driver.TurnOnAsync(CancellationToken.None),
                Throws.TypeOf<PartFailedException>());
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>A driver that hasn't qualified, or is locked out, refuses on and lights nothing.</summary>
    [Test]
    public async Task OnBeforeQualifying_OrLockedOut_IsRefused()
    {
        var unqualified = _bench.NewDriver();
        var lockedOut = _bench.NewDriver();
        await lockedOut.QualifyAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(async () => await unqualified.TurnOnAsync(CancellationToken.None),
                Throws.TypeOf<PartFailedException>());
            Assert.That(async () => await lockedOut.TurnOnAsync(CancellationToken.None),
                Throws.TypeOf<PartFailedException>());
            Assert.That(_bench.Hardware.IsLit, Is.False);
        });
    }

    /// <summary>
    /// An on given up while its marker is saved, whose clearing save then fails, still surfaces as given up: the lights
    /// locked out, nothing lit, and a start with no stop after finds the session interrupted.
    /// </summary>
    [Test]
    public async Task AnOnGivenUp_WhoseClearFails_StillSurfacesAsGivenUp_AndLocksOut()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        using var givenUp = new CancellationTokenSource();
        var token = givenUp.Token;
        _bench.Platform.HoldAt(FolderCall.Rename);
        _bench.Platform.FailAt(FolderCall.Rename, 2);
        var on = Task.Run(() => driver.TurnOnAsync(token));
        Assert.That(_bench.Platform.WaitUntilHeld(LightsBench.Wait), Is.True);

        await givenUp.CancelAsync();
        _bench.Platform.Release();

        Assert.That(async () => await on.WaitAsync(LightsBench.Wait), Throws.InstanceOf<OperationCanceledException>());
        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Locked()));
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.SaveFailed));
        });
        await driver.DisposeAsync();
        var next = await QualifiedAgainAsync();
        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(Locked()));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.InterruptedSession));
        });
    }

    /// <summary>A new driver over the same folder, qualified, as the program would be after a restart.</summary>
    private async Task<Drivers.InfraredLights.InfraredLightsDriver> QualifiedAgainAsync()
    {
        var driver = _bench.NewDriver();
        await driver.QualifyAsync(CancellationToken.None);
        return driver;
    }

    /// <summary>The lights' health while locked out.</summary>
    private static PartHealth Locked() =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.ProtectionLockout);
}
