using Nagwag.Devices.Contract.Lights;

namespace Nagwag.Devices.Drivers.InfraredLights.Hardware;

/// <summary>
/// The lights' hardware, as small as the driver needs: switch the output and read it back, read the current and the
/// board's temperature, assert the emergency inhibit, and state the fitted parts' limits.
/// </summary>
/// <remarks>
/// Ports and Adapters: the driver that protects the lights is written once against this port, so the pretend hardware
/// and the real board run the same protection, and one set of contract tests holds both.
/// </remarks>
public interface ILightsHardware
{
    /// <summary>The limits of the LED and its driver that this hardware has.</summary>
    LightsLimits Limits { get; }

    /// <summary>Switches the output on or off.</summary>
    Task SwitchAsync(LightsOutput output, CancellationToken cancellationToken);

    /// <summary>Reads back whether the output is lit.</summary>
    Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken);

    /// <summary>Reads the current and the board's temperature.</summary>
    Task<LightsReading> ReadAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Holds the output dark until the process ends: it waits for no other call and takes no lock another call holds,
    /// so it completes while a read or a switch is stuck, and once asserted, switching on reads back off.
    /// </summary>
    void AssertInhibit();
}
