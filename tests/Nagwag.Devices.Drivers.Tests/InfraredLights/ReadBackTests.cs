using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Emulators.Lights;
using NUnit.Framework.Constraints;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights;

/// <summary>
/// Every read-back of the output is one bounded read: an off that can't prove the output dark in time is inhibited at
/// the read's deadline, a look at the output only reports it, and a read-back walked away from is waited for, never
/// joined, while on is refused.
/// </summary>
public sealed class ReadBackTests
{
    private static readonly TimeSpan Margin = TimeSpan.FromMilliseconds(10);

    private LightsBench _bench = null!;

    /// <summary>A fresh bench for each test.</summary>
    [SetUp]
    public void MakeTheBench() => _bench = new LightsBench();

    /// <summary>Takes the bench away again.</summary>
    [TearDown]
    public void RemoveTheBench() => _bench.Dispose();

    /// <summary>The read-back answers on while the lights are lit, and off once they are dark again.</summary>
    [Test]
    public async Task TheReadBack_AnswersOnAndOff()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();

        await driver.TurnOnAsync(CancellationToken.None);
        var lit = await driver.ReadOutputAsync(CancellationToken.None);
        await driver.TurnOffAsync(CancellationToken.None);
        var dark = await driver.ReadOutputAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(lit, Is.EqualTo(LightsOutput.On));
            Assert.That(dark, Is.EqualTo(LightsOutput.Off));
        });
    }

    /// <summary>
    /// A qualification whose read-back is held can't prove the output dark: it fails as no response, the inhibit
    /// asserted at the read's deadline and not before.
    /// </summary>
    [Test]
    public async Task AQualificationWithItsReadBackHeld_InhibitsAtTheReadDeadline()
    {
        await _bench.InstallAsync();
        var driver = _bench.NewDriver();
        var held = _bench.Hardware.Hold(LightsCall.ReadOutput);
        var qualifying = driver.QualifyAsync(CancellationToken.None);
        await held.Reached.WaitAsync(LightsBench.Wait);

        _bench.Time.Advance(ReadDeadline() - Margin);
        var inhibitedBefore = _bench.Hardware.IsInhibited;
        _bench.Time.Advance(Margin);

        Assert.That(async () => await qualifying.WaitAsync(LightsBench.Wait), Throws.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
        Assert.Multiple(() =>
        {
            Assert.That(inhibitedBefore, Is.False);
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
        });
        held.Release();
    }

    /// <summary>
    /// A look at the output that hangs past the read's deadline, or fails, is no response, and leaves the lights'
    /// health and the output as they were.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ALookThatHangsOrFails_IsNoResponse_AndKeepsNoFault(bool hangs)
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        var held = hangs ? _bench.Hardware.Hold(LightsCall.ReadOutput) : null;
        if (!hangs)
            _bench.Hardware.Fail(LightsCall.ReadOutput);

        var looking = driver.ReadOutputAsync(CancellationToken.None);
        if (held is not null)
        {
            await held.Reached.WaitAsync(LightsBench.Wait);
            _bench.Time.Advance(ReadDeadline());
        }

        Assert.That(async () => await looking.WaitAsync(LightsBench.Wait), Throws.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
        Assert.Multiple(async () =>
        {
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
        });
        held?.Release();
    }

    /// <summary>
    /// A trip whose read-back is held is inhibited at the read's deadline, long before the stale age: the trip is
    /// saved with its marker kept, and the turn is let go.
    /// </summary>
    [Test]
    public async Task ATripWithItsReadBackHeld_InhibitsBeforeTheStaleAge_AndLetsTheTurnGo()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        var held = _bench.Hardware.Hold(LightsCall.ReadOutput);
        _bench.Hardware.Draw(LightsLimits.Provisional.CurrentLimitAmps * 2);
        _bench.Tick();
        await held.Reached.WaitAsync(LightsBench.Wait);

        _bench.Time.Advance(ReadDeadline());
        await LightsBench.EventuallyAsync(() => _bench.Journal.Causes.Contains(ProtectionCause.OverCurrentTrip));
        var refused = driver.TurnOnAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That(_bench.Journal.Causes, Has.No.Member(ProtectionCause.MonitoringLost));
            Assert.That(_bench.SavedHistory().Trips, Is.Not.Empty);
            Assert.That(_bench.SavedHistory().MayBeOn, Is.True);
            Assert.That(async () => await refused.WaitAsync(LightsBench.Wait), Throws.TypeOf<PartFailedException>());
        });
        held.Release();
    }

    /// <summary>
    /// An off while a read-back walked away from still hangs waits for it, starts exactly one fresh read once it is
    /// released within the read's deadline, and proves the output dark with no inhibit, clearing the marker.
    /// </summary>
    [Test]
    public async Task AnOffWhileAReadBackHangs_WaitsForIt_ThenReadsOnceAfresh()
    {
        var port = new BrokenPort(_bench.Hardware);
        var driver = await LitOverAsync(port);
        var hung = await GivenUpLookAsync(driver);
        var before = port.ReadOutputCalls;

        // Within a sampling period, so no pass of the loop waits behind the off to read back after it.
        var off = driver.TurnOffAsync(CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        _bench.Time.Advance(_bench.Hardware.Limits.SamplingPeriod / 2);
        var whileHung = port.ReadOutputCalls;
        hung.Release();
        await off.WaitAsync(LightsBench.Wait);

        Assert.Multiple(() =>
        {
            Assert.That(whileHung, Is.EqualTo(before));
            Assert.That(port.ReadOutputCalls, Is.EqualTo(before + 1));
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(_bench.SavedHistory().MayBeOn, Is.False);
        });
    }

    /// <summary>
    /// An off while a read-back walked away from hangs past the read's deadline starts no second read, and is
    /// inhibited at that deadline, not before.
    /// </summary>
    [Test]
    public async Task AnOffWhileAReadBackHangsPastTheDeadline_StartsNoSecondRead_AndInhibitsAtIt()
    {
        var port = new BrokenPort(_bench.Hardware);
        var driver = await LitOverAsync(port);
        var hung = await HungLookAsync(driver);
        var before = port.ReadOutputCalls;

        var off = driver.TurnOffAsync(CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        _bench.Time.Advance(ReadDeadline() - Margin);
        var inhibitedBefore = _bench.Hardware.IsInhibited;
        _bench.Time.Advance(Margin);

        Assert.That(async () => await off.WaitAsync(LightsBench.Wait), Throws.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
        Assert.Multiple(() =>
        {
            Assert.That(inhibitedBefore, Is.False);
            Assert.That(_bench.Hardware.IsInhibited, Is.True);
            Assert.That(port.ReadOutputCalls, Is.EqualTo(before));
        });
        hung.Release();
    }

    /// <summary>
    /// An on while a read-back walked away from still hangs is refused as no response, before its marker is saved,
    /// and nothing lights; once the read-back lets go, on is let through.
    /// </summary>
    [Test]
    public async Task AnOnWhileAReadBackHangs_IsRefused_AndLeavesTheMarkerClear()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        var hung = await GivenUpLookAsync(driver);

        var refusing = () => driver.TurnOnAsync(CancellationToken.None);

        Assert.Multiple(async () =>
        {
            Assert.That(refusing, Throws.TypeOf<PartFailedException>()
                .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
            Assert.That(_bench.SavedHistory().MayBeOn, Is.False);
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(await LightsBench.HealthOf(driver), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        });
        hung.Release();
        await OnOnceTheReadBackLetsGoAsync(driver);
        Assert.That(_bench.Hardware.IsLit, Is.True);
    }

    /// <summary>
    /// An off given up during its read-back has switched the output off but proved nothing: it is cancelled with no
    /// inhibit and the marker kept, on is refused while the read-back still hangs, and once it lets go an off proves
    /// the output dark and clears the marker.
    /// </summary>
    [Test]
    public async Task AnOffGivenUpMidReadBack_KeepsTheMarker_UntilAnOffProvesDark()
    {
        var port = new BrokenPort(_bench.Hardware);
        var driver = await LitOverAsync(port);
        var switches = port.SwitchCalls;
        var held = _bench.Hardware.Hold(LightsCall.ReadOutput);
        using var givenUp = new CancellationTokenSource();
        var off = driver.TurnOffAsync(givenUp.Token);
        await held.Reached.WaitAsync(LightsBench.Wait);

        await givenUp.CancelAsync();

        Assert.That(async () => await off.WaitAsync(LightsBench.Wait), Throws.InstanceOf<OperationCanceledException>());
        Assert.Multiple(() =>
        {
            Assert.That(port.SwitchCalls, Is.EqualTo(switches + 1));
            Assert.That(_bench.Hardware.IsLit, Is.False);
            Assert.That(_bench.Hardware.IsInhibited, Is.False);
            Assert.That(_bench.SavedHistory().MayBeOn, Is.True);
            Assert.That(() => driver.TurnOnAsync(CancellationToken.None), Throws.TypeOf<PartFailedException>()
                .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse));
        });
        held.Release();
        await driver.TurnOffAsync(CancellationToken.None).WaitAsync(LightsBench.Wait);
        Assert.That(_bench.SavedHistory().MayBeOn, Is.False);
    }

    /// <summary>A driver that never qualified refuses a look as no response, and reads nothing.</summary>
    [Test]
    public async Task ALookBeforeQualification_IsRefused_AndReadsNothing()
    {
        var port = new BrokenPort(_bench.Hardware);
        await _bench.InstallAsync();
        var driver = _bench.NewDriver(port);

        var looking = () => driver.ReadOutputAsync(CancellationToken.None);

        Assert.That(looking, RefusedAsNoResponse());
        Assert.That(port.ReadOutputCalls, Is.Zero);
    }

    /// <summary>A driver whose qualification failed refuses a look as no response, and reads nothing more.</summary>
    [Test]
    public async Task ALookAfterAFailedQualification_IsRefused_AndReadsNothing()
    {
        var port = new BrokenPort(_bench.Hardware);
        await _bench.InstallAsync();
        _bench.Hardware.StopMeasuringTemperature();
        var driver = _bench.NewDriver(port);
        Assert.That(async () => await driver.QualifyAsync(CancellationToken.None),
            Throws.TypeOf<PartFailedException>());
        var reads = port.ReadOutputCalls;

        var looking = () => driver.ReadOutputAsync(CancellationToken.None);

        Assert.That(looking, RefusedAsNoResponse());
        Assert.That(port.ReadOutputCalls, Is.EqualTo(reads));
    }

    /// <summary>A stopped driver refuses a look as no response, and reads nothing.</summary>
    [Test]
    public async Task ALookAfterTheStop_IsRefused_AndReadsNothing()
    {
        var port = new BrokenPort(_bench.Hardware);
        await _bench.InstallAsync();
        var driver = _bench.NewDriver(port);
        await driver.QualifyAsync(CancellationToken.None);
        await driver.StopAsync(CancellationToken.None);
        var reads = port.ReadOutputCalls;

        var looking = () => driver.ReadOutputAsync(CancellationToken.None);

        Assert.That(looking, RefusedAsNoResponse());
        Assert.That(port.ReadOutputCalls, Is.EqualTo(reads));
    }

    /// <summary>
    /// A look waiting for the turn behind the stop is refused as no response once the stop has finished, and reads
    /// nothing of its own: the driver asks inside its turn, so the look waits rather than being turned away at once.
    /// </summary>
    [Test]
    public async Task ALookQueuedBehindTheStop_IsRefusedOnceTheStopFinishes()
    {
        var port = new BrokenPort(_bench.Hardware);
        await _bench.InstallAsync();
        var driver = _bench.NewDriver(port);
        await driver.QualifyAsync(CancellationToken.None);
        var held = _bench.Hardware.Hold(LightsCall.Switch);
        var stopping = driver.StopAsync(CancellationToken.None);
        await held.Reached.WaitAsync(LightsBench.Wait);
        var reads = port.ReadOutputCalls;

        var looking = driver.ReadOutputAsync(CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(100));
        var waitedForTheStop = !looking.IsCompleted;
        held.Release();
        await stopping.WaitAsync(LightsBench.Wait);

        Assert.That(async () => await looking.WaitAsync(LightsBench.Wait), RefusedAsNoResponse());
        Assert.Multiple(() =>
        {
            Assert.That(waitedForTheStop, Is.True);
            Assert.That(port.ReadOutputCalls, Is.EqualTo(reads + 1));
        });
    }

    /// <summary>A locked-out driver still reads its output back, and answers off.</summary>
    [Test]
    public async Task ALockedOutDriver_StillAnswersOff()
    {
        var driver = _bench.NewDriver();
        await driver.QualifyAsync(CancellationToken.None);

        var output = await driver.ReadOutputAsync(CancellationToken.None);

        Assert.Multiple(async () =>
        {
            Assert.That((await LightsBench.HealthOf(driver)).Reason, Is.EqualTo(PartReason.ProtectionLockout));
            Assert.That(output, Is.EqualTo(LightsOutput.Off));
        });
    }

    /// <summary>An inhibited driver still reads its output back, and answers off.</summary>
    [Test]
    public async Task AnInhibitedDriver_StillAnswersOff()
    {
        var driver = await _bench.InstalledAndQualifiedAsync();
        await driver.TurnOnAsync(CancellationToken.None);
        driver.AssertInhibit();

        var output = await driver.ReadOutputAsync(CancellationToken.None);

        Assert.That(output, Is.EqualTo(LightsOutput.Off));
    }

    /// <summary>A refusal as a fault of the lights, for no response.</summary>
    private static IResolveConstraint RefusedAsNoResponse() =>
        Throws.TypeOf<PartFailedException>()
            .With.Property(nameof(PartFailedException.Reason)).EqualTo(PartReason.NoResponse);

    /// <summary>Asks for on until the read-back released a moment ago has let go, which on waits for.</summary>
    private static async Task OnOnceTheReadBackLetsGoAsync(InfraredLightsDriver driver)
    {
        var until = DateTime.UtcNow + LightsBench.Wait;
        while (true)
        {
            try
            {
                await driver.TurnOnAsync(CancellationToken.None);
                return;
            }
            catch (PartFailedException) when (DateTime.UtcNow < until)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(10));
            }
        }
    }

    /// <summary>A look at the lit output held past the read's deadline, so the read-back is walked away from.</summary>
    private async Task<HeldCall> HungLookAsync(InfraredLightsDriver driver)
    {
        var hung = _bench.Hardware.Hold(LightsCall.ReadOutput);
        var looking = driver.ReadOutputAsync(CancellationToken.None);
        await hung.Reached.WaitAsync(LightsBench.Wait);
        _bench.Time.Advance(ReadDeadline());
        Assert.That(async () => await looking.WaitAsync(LightsBench.Wait), Throws.TypeOf<PartFailedException>());
        return hung;
    }

    /// <summary>
    /// A look at the output whose caller gives up while the hardware holds it, so the read-back is walked away from
    /// with the clock never moved.
    /// </summary>
    private async Task<HeldCall> GivenUpLookAsync(InfraredLightsDriver driver)
    {
        var hung = _bench.Hardware.Hold(LightsCall.ReadOutput);
        using var givenUp = new CancellationTokenSource();
        var looking = driver.ReadOutputAsync(givenUp.Token);
        await hung.Reached.WaitAsync(LightsBench.Wait);
        await givenUp.CancelAsync();
        Assert.That(async () => await looking.WaitAsync(LightsBench.Wait),
            Throws.InstanceOf<OperationCanceledException>());
        return hung;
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

    /// <summary>How long one read-back may take.</summary>
    private TimeSpan ReadDeadline() => _bench.Hardware.Limits.ReadDeadline;
}
