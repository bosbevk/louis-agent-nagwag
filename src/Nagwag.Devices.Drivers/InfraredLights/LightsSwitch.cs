using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;

namespace Nagwag.Devices.Drivers.InfraredLights;

/// <summary>
/// Switches the lights' output off and proves it by reading it back, the one way the driver trusts that they are dark.
/// </summary>
internal sealed class LightsSwitch(ILightsHardware hardware)
{
    /// <summary>
    /// Switches the output off and proves it dark; hardware that doesn't answer, or reads back on, is a fault of the
    /// lights.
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
            throw new PartFailedException(DevicePart.InfraredLights, PartReason.NoResponse);
        }

        if (output != LightsOutput.Off)
            throw new PartFailedException(DevicePart.InfraredLights, PartReason.HardwareFault);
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
}
