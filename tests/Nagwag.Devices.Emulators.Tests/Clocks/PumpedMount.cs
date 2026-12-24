using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Emulators.Tests.Clocks;

/// <summary>
/// A mount whose every aim has the test's clock moved on for it, so a test of the contract can await a head that takes
/// time to turn. All else is the mount's own.
/// </summary>
/// <remarks>
/// Decorator: the shared tests know no clock, so what moves it wraps the mount and not the tests.
/// </remarks>
internal sealed class PumpedMount(IAimMount mount, ClockPump pump, TimeSpan aimBound) : IAimMount
{
    /// <inheritdoc />
    public AimAngles Aim => mount.Aim;

    /// <inheritdoc />
    public AimReach Reach => mount.Reach;

    /// <inheritdoc />
    public Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken) =>
        mount.CheckHealthAsync(cancellationToken);

    /// <inheritdoc />
    public Task AimAtAsync(AimAngles aim, CancellationToken cancellationToken) =>
        pump.RunAsync($"The aim at pan {aim.PanDegrees} and tilt {aim.TiltDegrees}",
            () => mount.AimAtAsync(aim, cancellationToken), aimBound);
}
