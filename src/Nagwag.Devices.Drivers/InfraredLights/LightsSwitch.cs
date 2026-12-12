using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.Protection;

namespace Nagwag.Devices.Drivers.InfraredLights;

/// <summary>
/// Switches the lights' output off and proves it by reading it back, the one way the driver trusts that they are dark.
/// An output it can't prove dark is inhibited, for good, before the fault is reported.
/// </summary>
internal sealed class LightsSwitch(ILightsHardware hardware, InhibitLatch inhibit)
{
    /// <summary>
    /// Switches the output off and proves it dark; hardware that doesn't answer, or reads back on, is a fault of the
    /// lights, and the inhibit darkens them anyway.
    /// </summary>
    public async Task EstablishOffAsync(CancellationToken cancellationToken)
    {
        LightsOutput output;
        try
        {
            await hardware.SwitchAsync(LightsOutput.Off, cancellationToken);
            output = await hardware.ReadOutputAsync(cancellationToken);
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            throw Inhibited(PartReason.NoResponse);
        }

        if (output != LightsOutput.Off)
            throw Inhibited(PartReason.HardwareFault);
    }

    /// <summary>Tries to switch the output off and prove it dark, answering whether it could.</summary>
    public async Task<bool> TryEstablishOffAsync(CancellationToken cancellationToken)
    {
        try
        {
            await EstablishOffAsync(cancellationToken);
            return true;
        }
        catch (PartFailedException)
        {
            return false;
        }
    }

    /// <summary>
    /// Asserts the inhibit, then gives the fault to report, so the lights are dark whatever the caller does.
    /// </summary>
    private PartFailedException Inhibited(PartReason reason)
    {
        inhibit.Assert();
        return new PartFailedException(DevicePart.InfraredLights, reason);
    }
}
