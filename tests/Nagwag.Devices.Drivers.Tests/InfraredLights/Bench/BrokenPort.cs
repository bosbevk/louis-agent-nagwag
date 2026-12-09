using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Emulators.Lights;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;

/// <summary>
/// The pretend lights behind a port a test can break: its read throws before it gives back a task, as a port with a
/// bug would, and its inhibit throws without asserting, as a bus that didn't answer.
/// </summary>
public sealed class BrokenPort(PretendLightsHardware hardware) : ILightsHardware
{
    /// <summary>Whether each read throws at once.</summary>
    public bool IsReadBroken { get; set; }

    /// <summary>Whether each inhibit throws, asserting nothing.</summary>
    public bool IsInhibitBroken { get; set; }

    /// <inheritdoc />
    public LightsLimits Limits => hardware.Limits;

    /// <inheritdoc />
    public Task SwitchAsync(LightsOutput output, CancellationToken cancellationToken) =>
        hardware.SwitchAsync(output, cancellationToken);

    /// <inheritdoc />
    public Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken) =>
        hardware.ReadOutputAsync(cancellationToken);

    /// <summary>The pretend lights' read, or a throw before any task once the read is broken.</summary>
    public Task<LightsReading> ReadAsync(CancellationToken cancellationToken) =>
        IsReadBroken
            ? throw new InvalidOperationException("the port's own bug")
            : hardware.ReadAsync(cancellationToken);

    /// <summary>The pretend lights' inhibit, or a throw once the inhibit is broken.</summary>
    public void AssertInhibit()
    {
        if (IsInhibitBroken)
            throw new IOException("the inhibit's own bus");
        hardware.AssertInhibit();
    }
}
