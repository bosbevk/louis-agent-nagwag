using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Health;

namespace Nagwag.Devices.Service.Presence;

/// <summary>
/// Keeps of a presence reading only the halves whose sensor the register holds as ok, and names each half it took
/// out, so a failed sensor's word never counts for someone there or for nobody there. The presence tool and the
/// controller's sampler both read presence through it.
/// </summary>
public sealed class PresenceEvidence(HealthRegister register)
{
    /// <summary>The radar's half of presence, asked about on its own.</summary>
    private static readonly CapabilityRule RadarAlone = new([DevicePart.Radar]);

    /// <summary>The heat sensor's half, asked about on its own.</summary>
    private static readonly CapabilityRule HeatAlone = new([DevicePart.HeatSensor]);

    /// <summary>
    /// The reading with each half the register doesn't hold as ok taken out and named. Asked after the read, it leaves
    /// out a sensor marked down while it was read too.
    /// </summary>
    public PresenceReply KeepOkHalves(PresenceReading reading)
    {
        var radar = register.Check(RadarAlone);
        var heat = register.Check(HeatAlone);
        return new PresenceReply(
            radar.IsMet ? reading.Radar : null,
            heat.IsMet ? reading.Heat : null,
            [.. radar.Failing, .. heat.Failing]);
    }
}
