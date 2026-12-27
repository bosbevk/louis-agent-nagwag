using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Presence;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence;

/// <summary>
/// A presence read that hangs, deaf to its token: the sampler is let go at the read's deadline with nothing read,
/// both sensors marked down as timed out, and no later sample reaches the sensors until that read ends; the samples
/// lost this way report sampling as failing until a reading comes in time; and the controller still stops when asked,
/// whether the read awaits or blocks its thread.
/// </summary>
public class OverdueSampleTests
{
    /// <summary>The presence read's deadline, the settings' default.</summary>
    private static readonly TimeSpan ReadDeadline = new PresenceOptions().ReadDeadline;

    /// <summary>How often the sensors are read, the settings' default.</summary>
    private static readonly TimeSpan SamplePeriod = new ControllerOptions().PresenceSamplePeriod;

    /// <summary>How long a test waits, in real time, for the controller to stop.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private ControllerRig _rig = null!;

    /// <summary>A test's own controller, fresh each time.</summary>
    [SetUp]
    public void SetUp() => _rig = new ControllerRig();

    /// <summary>Lets every held read go, so no thread stays blocked, then stops the controller.</summary>
    [TearDown]
    public async Task TearDown()
    {
        _rig.Presence.Reads.LetGo();
        await _rig.DisposeAsync();
    }

    /// <summary>
    /// A hung read lets the sampler go at its deadline with nothing read, though the radar would say someone is a
    /// metre away: both sensors are down as timed out, sampling is reported failing for both with one warning, and no
    /// later sample reaches the sensors while it still runs.
    /// </summary>
    [Test]
    public async Task AHungRead_EndsAtItsDeadline_WithNothingRead_AndHoldsBackLaterSamples()
    {
        await _rig.StartWatchingAsync();
        await HungReadAsync();
        var reachedAtTheHang = _rig.Presence.Reads.Reached;

        await _rig.PassTimeAsync(ReadDeadline + TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(ReasonOf(DevicePart.Radar), Is.EqualTo(PartReason.DriverTimedOut));
            Assert.That(ReasonOf(DevicePart.HeatSensor), Is.EqualTo(PartReason.DriverTimedOut));
            Assert.That(_rig.States.Current, Is.Not.EqualTo(OperatingState.Detection));
            Assert.That(_rig.Presence.Reads.Reached, Is.EqualTo(reachedAtTheHang));
            Assert.That(SamplingFaults().SelectMany(fault => fault.Parts), Is.EqualTo(IPresenceSensor.Parts));
            Assert.That(_rig.SamplerLogger.Lines.Select(line => line.Level), Is.EqualTo(new[] { LogLevel.Warning }));
            Assert.That(_rig.Running!.IsCompleted, Is.False);
        });
    }

    /// <summary>
    /// A health check marks both sensors ok again after a late read, but nobody has read them yet: sampling stays
    /// reported failing until a reading comes in time.
    /// </summary>
    [Test]
    public async Task AGoodCheckAfterALateRead_LeavesSamplingListed_UntilAReadingComesInTime()
    {
        await _rig.StartWatchingAsync();
        await HungReadAsync();
        await _rig.PassTimeAsync(ReadDeadline + TimeSpan.FromSeconds(2));
        var taken = _rig.Presence.Taken;
        _rig.Presence.Reads.LetGo();
        await UntilAsync(() => _rig.Presence.Taken > taken, "The hung read's end");

        // The clock stands still, so no sample is taken between the check and the look.
        await _rig.Register.RefreshAsync(CancellationToken.None);
        var listed = SamplingFaults().ToList();
        var radar = ReasonOf(DevicePart.Radar);
        var heatSensor = ReasonOf(DevicePart.HeatSensor);

        // One sample period, its read ended before anything moves the clock again, so it isn't overtaken.
        await _rig.ReadOnceAsync(Nobody());
        await UntilAsync(() => !SamplingFaults().Any(), "A reading in time");

        Assert.Multiple(() =>
        {
            Assert.That(radar, Is.Null);
            Assert.That(heatSensor, Is.Null);
            Assert.That(listed, Has.Count.EqualTo(1));
        });
        await UntilAsync(() => _rig.SamplerLogger.Lines.Count >= 2, "The word that sampling reads again");
        Assert.That(_rig.SamplerLogger.Lines[1].Text,
            Is.EqualTo(MessageText.Template(ControllerMessage.PresenceSamplingRecovered)));
    }

    /// <summary>Once the hung read ends, the next sample reaches the sensors again.</summary>
    [Test]
    public async Task OnceTheHungReadEnds_TheNextSampleReachesTheSensors()
    {
        await _rig.StartWatchingAsync();
        await HungReadAsync();
        await _rig.PassTimeAsync(ReadDeadline);
        var reachedWhileHung = _rig.Presence.Reads.Reached;

        _rig.Presence.Reads.LetGo();
        await _rig.PassTimeUntilAsync(() => _rig.Presence.Reads.Reached > reachedWhileHung, "A sample after the read",
            TimeSpan.FromSeconds(10));

        Assert.That(_rig.Presence.Reads.Reached, Is.GreaterThan(reachedWhileHung));
    }

    /// <summary>The controller stops when asked while a read hangs deaf to its token.</summary>
    [Test]
    public async Task TheControllerStops_WhileAReadHangsDeafToItsToken()
    {
        await _rig.StartWatchingAsync();
        await HungReadAsync();

        Assert.That(await StopsAsync(), Is.True, "The controller's stop waited for the hung read.");
    }

    /// <summary>The controller stops when asked while a read blocks the thread that called it.</summary>
    [Test]
    public async Task TheControllerStops_WhileAReadBlocksItsThread()
    {
        await _rig.StartWatchingAsync();
        await HungReadAsync(blockingTheThread: true);

        Assert.That(await StopsAsync(), Is.True, "The controller's stop waited for the blocked read.");
    }

    /// <summary>Whether the controller's stop ends, in real time, once asked.</summary>
    private async Task<bool> StopsAsync()
    {
        var stopping = _rig.DisposeAsync().AsTask();
        return await Task.WhenAny(stopping, Task.Delay(Patience)) == stopping;
    }

    /// <summary>
    /// Holds every read from now on, lets one sample period pass, and waits until its read has reached the sensors.
    /// </summary>
    private async Task HungReadAsync(bool blockingTheThread = false)
    {
        var before = _rig.Presence.Reads.Reached;
        _rig.Presence.Reads.Hold(blockingTheThread);
        _rig.Presence.Sense(Radar(1));

        // The clock runs the sampler's tick on the thread that moves it, which a read that blocks its caller's thread
        // could hold for good, so the clock moves on a thread of its own and the test waits only for the read. While
        // the camera watches, each period brings a read, so one is enough, and the clock never runs past the deadline
        // of a read still on its way.
        _ = Task.Run(() => _rig.PassTimeAsync(SamplePeriod));
        await UntilAsync(() => _rig.Presence.Reads.Reached > before, "A held read");
    }

    /// <summary>Why the register holds a part as it does.</summary>
    private PartReason? ReasonOf(DevicePart part) => _rig.Register.Parts.Single(health => health.Part == part).Reason;

    /// <summary>The faults of presence sampling the register holds now.</summary>
    private IEnumerable<MonitoringFault> SamplingFaults() =>
        _rig.Register.Report(_rig.States.Current, [], SwitchState.Off, newestEvent: null, PiWarmth.Unread).Monitoring
            .Where(fault => fault.Monitor == MonitoringKind.PresenceSampling);
}
