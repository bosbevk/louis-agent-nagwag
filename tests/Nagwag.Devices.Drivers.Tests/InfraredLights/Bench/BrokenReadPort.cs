using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Emulators.Lights;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;

/// <summary>
/// The pretend lights behind a port whose read, once broken, throws before it gives back a task, as a port with a bug
/// would, so a test can see what the driver does when its loop throws and ends.
/// </summary>
public sealed class BrokenReadPort(PretendLightsHardware hardware) : ILightsHardware
{
    /// <summary>Whether each read throws at once.</summary>
    public bool IsBroken { get; set; }

    /// <inheritdoc />
    public LightsLimits Limits => hardware.Limits;

    /// <inheritdoc />
    public Task SwitchAsync(LightsOutput output, CancellationToken cancellationToken) =>
        hardware.SwitchAsync(output, cancellationToken);

    /// <inheritdoc />
    public Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken) =>
        hardware.ReadOutputAsync(cancellationToken);

    /// <summary>The pretend lights' read, or a throw before any task once the port is broken.</summary>
    public Task<LightsReading> ReadAsync(CancellationToken cancellationToken) =>
        IsBroken ? throw new InvalidOperationException("the port's own bug") : hardware.ReadAsync(cancellationToken);

    /// <inheritdoc />
    public void AssertInhibit() => hardware.AssertInhibit();
}
