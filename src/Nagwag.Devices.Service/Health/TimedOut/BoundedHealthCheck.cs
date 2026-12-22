using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Health.TimedOut;

/// <summary>
/// A driver's health check held to the device's deadline: a check that runs past it, or that is asked while an earlier
/// call to the same parts still runs past its own, fails instead of holding up the refresh.
/// </summary>
/// <remarks>
/// Decorator: the register asks every driver the same way and knows nothing of deadlines, so the bound is wrapped
/// around each driver where the device is put together, and the driver keeps whatever else it is, its qualification
/// too.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class BoundedHealthCheck(
    IReportsHealth driver,
    IReadOnlyList<DevicePart> parts,
    OverdueCalls overdue,
    TimeSpan deadline) : IReportsHealth
{
    /// <summary>Asks the driver how its parts are doing, within the deadline.</summary>
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        overdue.RunAsync(parts, driver.CheckHealthAsync, deadline, CallerRelease.OnCancellation, cancellationToken);
}
