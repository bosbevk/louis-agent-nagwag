using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Service.Tests.Hosting.Composition;

/// <summary>
/// A pretend radar that is heard and sees nobody: frames of an empty room on the port's first link, enough to bring
/// the radar up and then one at its pace until this goes, so the driver over it calls the radar ok.
/// </summary>
internal sealed class HeardRadar : IAsyncDisposable
{
    /// <summary>How long this waits, in real time, for the radar's link and for it to come up.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>How often the frame is sent again, well inside the stale age.</summary>
    private static readonly TimeSpan FramePace = TimeSpan.FromMilliseconds(100);

    /// <summary>The radar's report of an empty room.</summary>
    private static readonly RadarReport Nobody = new(RadarTargetState.None, 0, 0, 0, 0, 0);

    private readonly CancellationTokenSource _ending = new();
    private readonly Task _resending;

    /// <summary>Starts sending this frame on the link at its pace.</summary>
    private HeardRadar(PretendRadarConnection link, byte[] frame) =>
        _resending = Task.Run(() => ResendAsync(link, frame, _ending.Token));

    /// <summary>
    /// Sends an empty room's frames on the port's first link, and answers once this sensor's own health check calls
    /// its radar ok; a link that never opens or a radar that never comes up fails the test.
    /// </summary>
    public static async Task<HeardRadar> StartAsync(PretendRadarPort port, IPresenceSensor sensor)
    {
        var opened = port.OpenedAsync(1);
        if (await Task.WhenAny(opened, Task.Delay(Patience)) != opened)
            Assert.Fail("The radar's first link never came.");
        var link = await opened;

        // A run of good frames brings the radar back, then one at its pace keeps its frames fresh.
        var frame = PretendRadarFrames.Of(Nobody);
        for (var sent = 0; sent < PresenceLimits.Provisional.GoodFramesToRecover; sent++)
            link.Send(frame);
        var radar = new HeardRadar(link, frame);
        try
        {
            await UntilUpAsync(sensor);
            return radar;
        }
        catch (Exception)
        {
            await radar.DisposeAsync();
            throw;
        }
    }

    /// <summary>Stops the frames.</summary>
    public async ValueTask DisposeAsync()
    {
        await _ending.CancelAsync();
        await _resending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _ending.Dispose();
    }

    /// <summary>
    /// Waits until the sensor's own health check calls its radar ok, and fails the test if it never does.
    /// </summary>
    private static async Task UntilUpAsync(IPresenceSensor sensor)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (true)
        {
            var health = await sensor.CheckHealthAsync(CancellationToken.None);
            if (health.Single(part => part.Part == DevicePart.Radar).Reason is null) return;
            if (patience.IsCancellationRequested)
                Assert.Fail("The heard radar never came up.");
            await Task.Delay(TimeSpan.FromMilliseconds(10), CancellationToken.None);
        }
    }

    /// <summary>Sends the frame at its pace until this goes, so the radar's frames never grow stale.</summary>
    private static async Task ResendAsync(PretendRadarConnection link, byte[] frame, CancellationToken ending)
    {
        using var pace = new PeriodicTimer(FramePace);
        while (await pace.WaitForNextTickAsync(ending))
            link.Send(frame);
    }
}
