using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Emulators.Lights;

namespace Nagwag.Devices.Emulators.Tests.Lights;

/// <summary>The pretend lights as a rig: what they say is lit is what is lit.</summary>
public sealed class PretendLightsRig : ILightsRig
{
    private readonly PretendLightsHardware _hardware = new();

    /// <inheritdoc />
    public ILightsHardware Hardware => _hardware;

    /// <inheritdoc />
    public bool IsLit => _hardware.IsLit;

    /// <inheritdoc />
    public HeldCall Hold(LightsCall call) => _hardware.Hold(call);
}
