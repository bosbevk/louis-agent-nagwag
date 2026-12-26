namespace Nagwag.Devices.Drivers.IntegrationTests.Bench;

/// <summary>The exceptions of decision record 0004 that let a real part be driven on the Pi bench.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public enum BenchAllowance
{
    /// <summary>The first exception: the real camera.</summary>
    RealCamera,

    /// <summary>The second exception: the PIR and the radar.</summary>
    PirAndRadar,

    /// <summary>
    /// The fifth exception: the ReSpeaker HAT's speaker, LEDs, button and microphones, each only once its proof is
    /// committed.
    /// </summary>
    ReSpeakerHat
}
