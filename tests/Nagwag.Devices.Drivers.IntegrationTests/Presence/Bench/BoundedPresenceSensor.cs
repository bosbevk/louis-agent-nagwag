using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;

namespace Nagwag.Devices.Drivers.IntegrationTests.Presence.Bench;

/// <summary>
/// The presence sensor as a bench check gets it: the driver, with a deadline on everything that is asked of it. A
/// driver that hangs lets its check go there, and its bound knows that the call still runs.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class BoundedPresenceSensor(
    IPresenceSensor driver, BenchBound bound, TimeSpan readDeadline, TimeSpan checkDeadline) : IPresenceSensor
{
    /// <summary>How far the driver says its radar reaches. Whoever asks waits for it on their own thread.</summary>
    public double RadarReachMetres =>
        bound.RunAsync(_ => Task.FromResult(driver.RadarReachMetres), readDeadline, CancellationToken.None,
            nameof(RadarReachMetres)).GetAwaiter().GetResult();

    /// <inheritdoc />
    public Task<PresenceReading> ReadAsync(CancellationToken cancellationToken) =>
        bound.RunAsync(driver.ReadAsync, readDeadline, cancellationToken, nameof(ReadAsync));

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        bound.RunAsync(driver.CheckHealthAsync, checkDeadline, cancellationToken, nameof(CheckHealthAsync));
}
