using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights;

/// <summary>
/// Every switch is bounded: one past its deadline inhibits the lights and lets the turn go, a switch walked away from
/// is never joined by another, the slowest off that still succeeds ends within the stale age, a save comes only with a
/// change, and an on given up on never lights.
/// </summary>
public sealed class SwitchTests
{
    private static readonly TimeSpan Margin = TimeSpan.FromMilliseconds(10);

    private LightsBench _bench = null!;

    /// <summary>A fresh bench for each test.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new LightsBench();

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>
    /// An off whose switch hangs fails as no response, the inhibit asserted at the switch's deadline and not before,
    /// and the turn let go, so the output can be read back at once.
    /// </summary>
    [Test]
    public async Task AnOffWhoseSwitchHangs_InhibitsAtTheSwitchDeadline_AndLetsTheTurnGo()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        var held = _bench.Hardware.Hold(LightsCall.Switch);
        var off = driver.TurnOffAsync(CancellationToken.None);
        await held.Reached.WaitAsync(LightsBench.Wait);

        _bench.Time.Advance(SwitchDeadline() - Margin);
        var inhibitedBefore = _bench.Hardware.IsInhibited;
        _bench.Time.Advance(Margin);

        Assert.That(async () => await off.WaitAsync(LightsBench.Wait), Throws.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
        var output = await driver.ReadOutputAsync(CancellationToken.None).WaitAsync(LightsBench.Wait);
        Assert.Multiple(() =>
        {
            Assert.That(inhibitedBefore, Is.False);
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That(output, Is.EqualTo(LightsOutput.Off));
        });
        held.Release();
    }

    /// <summary>
    /// A second off while that switch still hangs starts no switch of its own, and proves the output dark by its
    /// read-back, clearing the marker.
    /// </summary>
    [Test]
    public async Task ASecondOffWhileASwitchHangs_StartsNoSwitch_AndProvesDark()
    {
        var port = new BrokenPort(_bench.Hardware);
        var driver = await LitOverAsync(port);
        var held = await HungOffAsync(driver);
        var switches = port.SwitchCalls;

        await driver.TurnOffAsync(CancellationToken.None).WaitAsync(LightsBench.Wait);

        Assert.Multiple(() =>
        {
            Assert.That(port.SwitchCalls, Is.EqualTo(switches));
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(_bench.SavedHistory().MayBeOn, Is.False);
        });
        held.Release();
    }

    /// <summary>
    /// An on whose switch hangs is inhibited at the switch's deadline, and a later off proves the output dark, so the
    /// next start is no interrupted session.
    /// </summary>
    [Test]
    public async Task AnOnWhoseSwitchHangs_Inhibits_AndALaterOffProvesDark()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        var held = _bench.Hardware.Hold(LightsCall.Switch);
        var on = driver.TurnOnAsync(CancellationToken.None);
        await held.Reached.WaitAsync(LightsBench.Wait);
        _bench.Time.Advance(SwitchDeadline());
        Assert.That(async () => await on.WaitAsync(LightsBench.Wait), Throws.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
        var inhibited = _bench.Hardware.IsInhibited;

        await driver.TurnOffAsync(CancellationToken.None).WaitAsync(LightsBench.Wait);
        var next = await _bench.RestartAsync(driver);

        Assert.Multiple(async () =>
        {
            Assert.That(inhibited, Is.True);
            Assert.That(_bench.SavedHistory().MayBeOn, Is.False);
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.InterruptedSession));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        });
        held.Release();
    }

    /// <summary>
    /// An on whose switch fails is no response, never the hardware's own failure: the inhibit asserted, the fault
    /// kept, and the turn let go, so the output can be read back at once.
    /// </summary>
    [Test]
    public async Task AnOnWhoseSwitchFails_IsNoResponse_Inhibited_AndLetsTheTurnGo()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        _bench.Hardware.Fail(LightsCall.Switch);

        var turningOn = () => driver.TurnOnAsync(CancellationToken.None);

        Assert.That(turningOn, Throws.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
        var output = await driver.ReadOutputAsync(CancellationToken.None).WaitAsync(LightsBench.Wait);
        Assert.Multiple(async () =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(Unavailable(PartReason.NoResponse)));
            Assert.That(output, Is.EqualTo(LightsOutput.Off));
        });
    }

    /// <summary>
    /// After an on whose switch failed, an off proves the output dark and clears the marker, so the next start is no
    /// interrupted session.
    /// </summary>
    [Test]
    public async Task AfterAFailedOnsSwitch_AnOffProvesDark_AndTheNextStartIsClean()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        _bench.Hardware.Fail(LightsCall.Switch);
        Assert.That(async () => await driver.TurnOnAsync(CancellationToken.None), Throws.TypeOf<PartFailedException>());

        await driver.TurnOffAsync(CancellationToken.None).WaitAsync(LightsBench.Wait);
        var next = await _bench.RestartAsync(driver);

        Assert.Multiple(async () =>
        {
            Assert.That(_bench.SavedHistory().MayBeOn, Is.False);
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.InterruptedSession));
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        });
    }

    /// <summary>An off whose switch fails is no response, the inhibit asserted first.</summary>
    [Test]
    public async Task AnOffWhoseSwitchFails_IsNoResponse_AndInhibits()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        _bench.Hardware.Fail(LightsCall.Switch);

        var turningOff = () => driver.TurnOffAsync(CancellationToken.None);

        Assert.That(turningOff, Throws.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
        Assert.That(_bench.Hardware.IsInhibited, Is.True);
    }

    /// <summary>
    /// An off given up while its switch hangs still waits for the switch to its deadline, and is inhibited there as
    /// no response: the caller's token never reaches a switch once begun.
    /// </summary>
    [Test]
    public async Task AnOffGivenUpMidSwitch_RunsToTheSwitchDeadline()
    {
        var port = new BrokenPort(_bench.Hardware);
        var driver = await LitOverAsync(port);
        var held = _bench.Hardware.Hold(LightsCall.Switch);
        using var givenUp = new CancellationTokenSource();
        var off = driver.TurnOffAsync(givenUp.Token);
        await held.Reached.WaitAsync(LightsBench.Wait);

        await givenUp.CancelAsync();
        _bench.Time.Advance(SwitchDeadline() - Margin);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        var finishedBefore = off.IsCompleted;
        var inhibitedBefore = _bench.Hardware.IsInhibited;
        _bench.Time.Advance(Margin);

        Assert.That(async () => await off.WaitAsync(LightsBench.Wait), Throws.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
        Assert.Multiple(() =>
        {
            Assert.That(finishedBefore, Is.False);
            Assert.That(inhibitedBefore, Is.False);
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That(port.LastSwitchToken.CanBeCanceled, Is.False);
        });
        held.Release();
    }

    /// <summary>
    /// A port whose switch throws a cancellation of its own, with no caller's token cancelled, is no response like any
    /// failed switch: the on inhibits, its marker kept as saved, and the off after it inhibits too.
    /// </summary>
    [Test]
    public async Task ASwitchThatCancelsItself_IsNoResponse_ForOnAndOff()
    {
        var port = new BrokenPort(_bench.Hardware);
        await _bench.InstallAsync();
        var driver = _bench.NewDriver(port);
        await driver.QualifyAsync(CancellationToken.None);
        port.SwitchFailure = new OperationCanceledException();

        var turningOn = () => driver.TurnOnAsync(CancellationToken.None);
        var turningOff = () => driver.TurnOffAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(turningOn, Throws.TypeOf<PartFailedException>()
                .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That(_bench.SavedHistory().MayBeOn, Is.True);
            Assert.That(turningOff, Throws.TypeOf<PartFailedException>()
                .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
            Assert.That(port.SwitchCalls, Is.EqualTo(3));
        });
    }

    /// <summary>
    /// The slowest off that still succeeds, behind a pass whose read took all but the last moment of its deadline,
    /// with a switch and a read-back that each do the same, clears the marker, where the risk ends, within the stale
    /// age of that pass's stamp: nothing inhibited, and monitoring never lost.
    /// </summary>
    [Test]
    public async Task TheSlowestOffThatSucceeds_EndsWithinTheStaleAge()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        var read = _bench.Hardware.Hold(LightsCall.Read);
        _bench.Tick();
        await read.Reached.WaitAsync(LightsBench.Wait);

        // The pass is stamped as of when its read began, which is now on the fake clock.
        var stampedAt = _bench.Time.GetTimestamp();
        var off = driver.TurnOffAsync(CancellationToken.None);
        var switching = _bench.Hardware.Hold(LightsCall.Switch);
        var readBack = _bench.Hardware.Hold(LightsCall.ReadOutput);

        _bench.Time.Advance(ReadDeadline() - Margin);
        read.Release();
        await switching.Reached.WaitAsync(LightsBench.Wait);
        _bench.Time.Advance(SwitchDeadline() - Margin);
        switching.Release();
        await readBack.Reached.WaitAsync(LightsBench.Wait);
        _bench.Time.Advance(ReadDeadline() - Margin);
        readBack.Release();
        await off.WaitAsync(LightsBench.Wait);
        var took = _bench.Time.GetElapsedTime(stampedAt);

        Assert.Multiple(async () =>
        {
            Assert.That(took, Is.LessThanOrEqualTo(_bench.Hardware.Limits.StaleAge));
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.MonitoringLost));
            Assert.That(_bench.SavedHistory().MayBeOn, Is.False);
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        });
    }

    /// <summary>
    /// With the lights on, an on and an off queued behind a pass never both go before the next pass: it reads after
    /// the on's switch and before the off's, so with every call slow but in time nothing is inhibited.
    /// </summary>
    [Test]
    public async Task TheNextPass_ReadsBetweenTwoQueuedOperations_WithTheLightsOn()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        var read = _bench.Hardware.Hold(LightsCall.Read);
        _bench.Tick();
        await read.Reached.WaitAsync(LightsBench.Wait);
        var onsSwitch = _bench.Hardware.Hold(LightsCall.Switch);
        var on = driver.TurnOnAsync(CancellationToken.None);
        var off = driver.TurnOffAsync(CancellationToken.None);

        _bench.Time.Advance(ReadDeadline() - Margin);
        read.Release();
        await onsSwitch.Reached.WaitAsync(LightsBench.Wait);

        await ThenTheNextPassReadsBeforeTheOffAsync(onsSwitch, on, off);
    }

    /// <summary>
    /// With the lights off, an on and an off queued behind a pass and its dark read-back never both go before the next
    /// pass: it reads after the on's switch and before the off's, so with every call slow but in time nothing is
    /// inhibited.
    /// </summary>
    [Test]
    public async Task TheNextPass_ReadsBetweenTwoQueuedOperations_WithTheLightsOff()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        var read = _bench.Hardware.Hold(LightsCall.Read);
        _bench.Tick();
        await read.Reached.WaitAsync(LightsBench.Wait);
        var darkReadBack = _bench.Hardware.Hold(LightsCall.ReadOutput);
        var onsSwitch = _bench.Hardware.Hold(LightsCall.Switch);
        var on = driver.TurnOnAsync(CancellationToken.None);
        var off = driver.TurnOffAsync(CancellationToken.None);

        _bench.Time.Advance(ReadDeadline() - Margin);
        read.Release();
        await darkReadBack.Reached.WaitAsync(LightsBench.Wait);
        _bench.Time.Advance(ReadDeadline() - Margin);
        darkReadBack.Release();
        await onsSwitch.Reached.WaitAsync(LightsBench.Wait);

        await ThenTheNextPassReadsBeforeTheOffAsync(onsSwitch, on, off);
    }

    /// <summary>A second on and a second off in a row each save nothing.</summary>
    [Test]
    public async Task ARepeatedOn_AndARepeatedOff_EachSaveNothing()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();

        await driver.TurnOnAsync(CancellationToken.None);
        var afterOn = _bench.FolderBytes();
        await driver.TurnOnAsync(CancellationToken.None);
        var afterSecondOn = _bench.FolderBytes();
        await driver.TurnOffAsync(CancellationToken.None);
        var afterOff = _bench.FolderBytes();
        await driver.TurnOffAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(afterSecondOn, Is.EqualTo(afterOn));
            Assert.That(_bench.FolderBytes(), Is.EqualTo(afterOff));
        });
    }

    /// <summary>
    /// One on and one off with the board cool save exactly twice: the save set to fail third is the next on's, never
    /// one of the toggle's.
    /// </summary>
    [Test]
    public async Task OneToggleWithTheBoardCool_SavesExactlyTwice()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        _bench.Platform.FailAt(FolderCall.Rename, 3);

        await driver.TurnOnAsync(CancellationToken.None);
        await driver.TurnOffAsync(CancellationToken.None);
        var afterToggle = await LightsBench.HealthOf(driver);
        var third = () => driver.TurnOnAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(afterToggle, Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(third, Throws.TypeOf<PartFailedException>()
                .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.ProtectionLockout));
            Assert.That(_bench.Journal.Causes, Has.Member(ProtectionCause.SaveFailed));
        });
    }

    /// <summary>
    /// An on whose caller gives up while its marker is saved never lights: the driver checks the token last, asks the
    /// hardware for no switch at all, and clears the marker it saved, so a start with no stop after finds no session.
    /// </summary>
    [Test]
    public async Task AnOnGivenUpBeforeItsSwitch_NeverLights()
    {
        var port = new BrokenPort(_bench.Hardware);
        await _bench.InstallAsync();
        var driver = _bench.NewDriver(port);
        await driver.QualifyAsync(CancellationToken.None);
        var switches = port.SwitchCalls;
        using var givenUp = new CancellationTokenSource();
        var token = givenUp.Token;
        _bench.Platform.HoldAt(FolderCall.Rename);
        var on = Task.Run(() => driver.TurnOnAsync(token));
        Assert.That(_bench.Platform.WaitUntilHeld(LightsBench.Wait), Is.True);

        await givenUp.CancelAsync();
        _bench.Platform.Release();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await on.WaitAsync(LightsBench.Wait),
                Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(port.SwitchCalls, Is.EqualTo(switches));
        });
        Assert.That(_bench.SavedHistory().MayBeOn, Is.False);
        var next = await _bench.RestartAsync(driver);
        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(next), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.InterruptedSession));
        });
    }

    /// <summary>
    /// An off over lit lights whose switch hangs past its deadline, so the switch is walked away from.
    /// </summary>
    private async Task<HeldCall> HungOffAsync(InfraredLightsDriver driver)
    {
        var held = _bench.Hardware.Hold(LightsCall.Switch);
        var off = driver.TurnOffAsync(CancellationToken.None);
        await held.Reached.WaitAsync(LightsBench.Wait);
        _bench.Time.Advance(SwitchDeadline());
        Assert.That(async () => await off.WaitAsync(LightsBench.Wait), Throws.TypeOf<PartFailedException>());
        return held;
    }

    /// <summary>
    /// With the on held at its switch, lets it answer just in time and shows the next pass's read reached before the
    /// off's switch; then lets both answer just in time, and checks nothing was inhibited or lost.
    /// </summary>
    private async Task ThenTheNextPassReadsBeforeTheOffAsync(HeldCall onsSwitch, Task on, Task off)
    {
        // By now the next pass waits for the turn behind the on; its read and the off's switch are held to see which
        // comes first.
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        var offsSwitch = _bench.Hardware.Hold(LightsCall.Switch);
        var nextRead = _bench.Hardware.Hold(LightsCall.Read);
        _bench.Time.Advance(SwitchDeadline() - Margin);
        onsSwitch.Release();
        await on.WaitAsync(LightsBench.Wait);

        await Task.WhenAny(nextRead.Reached, offsSwitch.Reached).WaitAsync(LightsBench.Wait);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        Assert.Multiple(() =>
        {
            Assert.That(nextRead.Reached.IsCompleted, Is.True);
            Assert.That(offsSwitch.Reached.IsCompleted, Is.False);
        });

        _bench.Time.Advance(ReadDeadline() - Margin);
        nextRead.Release();
        await offsSwitch.Reached.WaitAsync(LightsBench.Wait);
        _bench.Time.Advance(SwitchDeadline() - Margin);
        offsSwitch.Release();
        await off.WaitAsync(LightsBench.Wait);
        nextRead.Release();

        Assert.Multiple(() =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.MonitoringLost));
        });
    }

    /// <summary>A driver over this port, its history installed, qualified and switched on.</summary>
    private async Task<InfraredLightsDriver> LitOverAsync(BrokenPort port)
    {
        await _bench.InstallAsync();
        var driver = _bench.NewDriver(port);
        await driver.QualifyAsync(CancellationToken.None);
        await driver.TurnOnAsync(CancellationToken.None);
        return driver;
    }

    /// <summary>The lights' health while unavailable for this reason.</summary>
    private static PartHealth Unavailable(PartReason reason) =>
        new(DevicePart.InfraredLights, PartCondition.Unavailable, reason);

    /// <summary>How long one switch may take.</summary>
    private TimeSpan SwitchDeadline() => _bench.Hardware.Limits.SwitchDeadline;

    /// <summary>How long one read may take.</summary>
    private TimeSpan ReadDeadline() => _bench.Hardware.Limits.ReadDeadline;
}
