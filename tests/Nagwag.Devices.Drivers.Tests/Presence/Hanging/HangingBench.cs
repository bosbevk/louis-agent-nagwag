using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;
using Nagwag.Devices.Drivers.Tests.Presence.Hardware;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Drivers.Tests.Presence.Hanging;

/// <summary>
/// The presence sensor's driver on the computer's own clock, within short limits, over a pretend radar that sends a
/// frame every few milliseconds, as a real one does by itself. Here each of the driver's loops has its own timer and
/// its own thread, as on the device, so a line that hangs holds up only what the driver lets it hold up.
/// </summary>
internal sealed class HangingBench : IAsyncDisposable
{
    /// <summary>How long the heat sensor's line may go unread, and the radar unheard, here.</summary>
    public static readonly TimeSpan StaleAge = TimeSpan.FromSeconds(1);

    /// <summary>How long the radar's line may be at odds with its frames, or hang, here.</summary>
    public static readonly TimeSpan CrossCheckBound = TimeSpan.FromSeconds(1);

    private static readonly TimeSpan Period = TimeSpan.FromMilliseconds(20);

    private readonly CancellationTokenSource _framesEnd = new();
    private volatile RadarReport _seen = new(RadarTargetState.None, 0, 0, 0, 0, 0);
    private Task _frames = Task.CompletedTask;

    /// <summary>A driver over two low lines and a radar that sees nobody, not yet started.</summary>
    public HangingBench()
    {
        // A stuck line is no part of these tests, so its bound lies far past the end of each.
        var limits = SampleLimits.Limits(linesPeriod: Period, staleAge: StaleAge, heatLineStaleAge: StaleAge,
            crossCheckBound: CrossCheckBound, noOneDuration: TimeSpan.Zero, stuckHighBound: TimeSpan.FromMinutes(5),
            sightingHold: TimeSpan.FromMilliseconds(100));
        Driver = new PresenceSensorDriver(Pir, RadarOut, Port, limits, Journal, TimeProvider.System);
    }

    /// <summary>The heat sensor's pretend line.</summary>
    public PretendSensorLine Pir { get; } = new();

    /// <summary>The radar's pretend line.</summary>
    public PretendSensorLine RadarOut { get; } = new();

    /// <summary>The pretend radar's port.</summary>
    public PretendRadarPort Port { get; } = new();

    /// <summary>Every note the driver sent.</summary>
    public RecordingPresenceJournal Journal { get; } = new();

    /// <summary>The driver under test.</summary>
    public PresenceSensorDriver Driver { get; }

    /// <summary>The heat sensor's health, as a check answers it now.</summary>
    public PartHealth HeatHealth => Driver.CheckHealthAsync(CancellationToken.None).Result[1];

    /// <summary>The radar's health, as a check answers it now.</summary>
    public PartHealth RadarHealth => Driver.CheckHealthAsync(CancellationToken.None).Result[0];

    /// <summary>What a read answers now, or none when it throws a part's fault instead.</summary>
    public PresenceReading? Reading
    {
        get
        {
            var read = Driver.ReadAsync(CancellationToken.None);
            return read.IsCompletedSuccessfully ? read.Result : null;
        }
    }

    /// <summary>The line of this part.</summary>
    public PretendSensorLine LineOf(DevicePart part) => part == DevicePart.HeatSensor ? Pir : RadarOut;

    /// <summary>
    /// Starts the driver with its radar sending frames, and holds this part's line: from its first read on, or once
    /// both sensors have been ok a while.
    /// </summary>
    public async Task StartAndHoldAsync(DevicePart hanging, bool atTheStart)
    {
        var line = LineOf(hanging);
        if (atTheStart) line.HoldReads();

        // On a thread of its own, so a start that hangs with the line fails the test and never holds it.
        var start = Task.Run(() => Driver.QualifyAsync(CancellationToken.None));
        await Task.WhenAny(start, Task.Delay(LightsBench.Wait));
        Assert.That(start.IsCompletedSuccessfully, Is.True, "the start came back beside a line that hangs");
        _frames = SendFramesAsync(await Port.OpenedAsync(1).WaitAsync(LightsBench.Wait));

        if (!atTheStart)
        {
            await LightsBench.EventuallyAsync(() =>
                HeatHealth.Condition == PartCondition.Ok && RadarHealth.Condition == PartCondition.Ok);
            line.HoldReads();
        }

        await LightsBench.EventuallyAsync(() => line.HeldReads == 1);
    }

    /// <summary>Has the radar's frames and its line see somebody walk past, this far off.</summary>
    public void WalkPastTheRadar(int centimetres)
    {
        _seen = new RadarReport(RadarTargetState.Moving, centimetres, 60, 0, 0, centimetres);
        RadarOut.Set(true);
    }

    /// <summary>Lets the time of every bound here pass, then waits until this line has been read some more.</summary>
    public async Task PassEveryBoundAsync(PretendSensorLine working)
    {
        await Task.Delay(CrossCheckBound + StaleAge);
        var before = working.Reads;
        await LightsBench.EventuallyAsync(() => working.Reads >= before + 5);
    }

    /// <summary>Lets go of both lines, stops the frames and lets the driver go.</summary>
    public async ValueTask DisposeAsync()
    {
        Pir.LetGo();
        RadarOut.LetGo();
        await _framesEnd.CancelAsync();
        await _frames.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await Driver.DisposeAsync();
        _framesEnd.Dispose();
    }

    /// <summary>Sends a frame of what the radar sees now, again and again, until the bench ends.</summary>
    private async Task SendFramesAsync(PretendRadarConnection link)
    {
        using var beat = new PeriodicTimer(Period);
        while (await beat.WaitForNextTickAsync(_framesEnd.Token))
            link.Send(PretendRadarFrames.Of(_seen));
    }
}
