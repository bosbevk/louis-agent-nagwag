using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence;

/// <summary>
/// The real presence driver over the pretend lines and radar, started as the device service starts it, within the
/// provisional limits on the real clock: its lines set as a scene asks, and, when the scene's radar is heard, the
/// radar brought up on frames of one report that keep coming until the scene ends.
/// </summary>
public sealed class PresenceSensorDriverScene : IAsyncDisposable
{
    /// <summary>How long the scene waits, in real time, for the radar to come up.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>How often the heard radar's frame is sent again, well inside the stale age.</summary>
    private static readonly TimeSpan FramePace = TimeSpan.FromMilliseconds(100);

    private readonly CancellationTokenSource _ending = new();
    private readonly PretendRadarPort _port = new();
    private readonly PretendSensorLine _pir = new();
    private Task _resending = Task.CompletedTask;

    /// <summary>Builds the driver over lines set as given, and starts it.</summary>
    private PresenceSensorDriverScene(bool pirHigh, bool radarOutHigh)
    {
        var radarOut = new PretendSensorLine();
        _pir.Set(pirHigh);
        radarOut.Set(radarOutHigh);
        Driver = new PresenceSensorDriver(_pir, radarOut, _port, PresenceLimits.Provisional, new UnreadJournal(),
            TimeProvider.System);

        // The start waits for the first read of both lines, so what they say is already in the scene once it returns.
        Driver.QualifyAsync(CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <summary>The driver under test.</summary>
    public PresenceSensorDriver Driver { get; }

    /// <summary>A scene whose radar never sends a frame, so only its line can say anything.</summary>
    public static PresenceSensorDriverScene StartWithRadarUnheard(bool pirHigh, bool radarOutHigh) =>
        new(pirHigh, radarOutHigh);

    /// <summary>A scene whose radar sends frames of this report from the start, up before it is given.</summary>
    public static PresenceSensorDriverScene StartWithRadarHeard(bool pirHigh, bool radarOutHigh, RadarReport report)
    {
        var scene = new PresenceSensorDriverScene(pirHigh, radarOutHigh);
        try
        {
            scene.BringTheRadarUpAsync(report).GetAwaiter().GetResult();
            return scene;
        }
        catch (Exception)
        {
            // A radar that never came up still leaves a driver whose loops must end.
            scene.DisposeAsync().AsTask().GetAwaiter().GetResult();
            throw;
        }
    }

    /// <summary>The heard radar sends no frame from now on.</summary>
    public void StopRadarFrames() => _ending.Cancel();

    /// <summary>The heat sensor's line can't be read from now on.</summary>
    public void FailHeatLine() => _pir.FailReads();

    /// <summary>The heat sensor's line goes high, and the driver has read it so once this ends.</summary>
    public Task RaiseHeatLineAsync()
    {
        _pir.Set(true);
        return WaitForAReadAsync();
    }

    /// <summary>The heat sensor's line goes low, and the driver has read it so for its lasting low by then.</summary>
    public async Task RestHeatLineAsync()
    {
        _pir.Set(false);
        await WaitForAReadAsync();
        await Task.Delay(PresenceLimits.Provisional.LastingLow);
        await WaitForAReadAsync();
    }

    /// <summary>Stops the frames, then signals the driver's loops to end.</summary>
    public async ValueTask DisposeAsync()
    {
        await _ending.CancelAsync();
        await _resending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await Driver.DisposeAsync();
        _ending.Dispose();
    }

    /// <summary>Waits until the driver has taken in a read of the heat sensor's line that began after now.</summary>
    private async Task WaitForAReadAsync()
    {
        // One read may be under way already, and the last one counted may not have reached the driver's watch yet.
        var taken = _pir.Reads + 3;
        using var patience = new CancellationTokenSource(Patience);
        while (_pir.Reads < taken)
        {
            if (patience.IsCancellationRequested)
                Assert.Fail("The heat sensor's line was never read.");
            await Task.Delay(TimeSpan.FromMilliseconds(10), CancellationToken.None);
        }
    }

    /// <summary>
    /// Sends frames of the report on the first link, a run long enough to bring the radar up and then one at its pace,
    /// and waits until the radar's health is ok.
    /// </summary>
    private async Task BringTheRadarUpAsync(RadarReport report)
    {
        var link = await _port.OpenedAsync(1).WaitAsync(Patience);
        var frame = PretendRadarFrames.Of(report);
        for (var sent = 0; sent < PresenceLimits.Provisional.GoodFramesToRecover; sent++)
            link.Send(frame);
        _resending = Task.Run(() => ResendAsync(link, frame, _ending.Token));

        using var patience = new CancellationTokenSource(Patience);
        while (!await RadarIsOkAsync())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail("The scene's radar never came up.");
            await Task.Delay(TimeSpan.FromMilliseconds(10), CancellationToken.None);
        }
    }

    /// <summary>Whether the driver's health check shows the radar ok now.</summary>
    private async Task<bool> RadarIsOkAsync()
    {
        var health = await Driver.CheckHealthAsync(CancellationToken.None);
        return health.Single(part => part.Part == DevicePart.Radar).Reason is null;
    }

    /// <summary>Sends the frame at its pace until the scene ends, so the radar's frames never grow stale.</summary>
    private static async Task ResendAsync(PretendRadarConnection link, byte[] frame, CancellationToken ending)
    {
        using var pace = new PeriodicTimer(FramePace);
        while (await pace.WaitForNextTickAsync(ending))
            link.Send(frame);
    }

    /// <summary>A journal nobody reads: the contract asks nothing of what the driver notes.</summary>
    private sealed class UnreadJournal : IPresenceJournal
    {
        /// <summary>Lets the note go.</summary>
        public void Write(PresenceNote note)
        {
        }
    }
}
