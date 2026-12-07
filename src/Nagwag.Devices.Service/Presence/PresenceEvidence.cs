using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Health;

namespace Nagwag.Devices.Service.Presence;

/// <summary>
/// Keeps of a presence reading only the halves whose sensor the register holds as ok and its health check can still
/// see, and names each half it took out, so a sensor's word that can't be trusted never counts for someone there or
/// for nobody there. The presence tool and the controller's sampler both read presence through it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: a presence reading counts only while its health check can see its sensor</seealso>
public sealed class PresenceEvidence(HealthRegister register)
{
    /// <summary>The radar's half of presence, asked about on its own.</summary>
    private static readonly CapabilityRule RadarAlone = new([DevicePart.Radar]);

    /// <summary>The heat sensor's half, asked about on its own.</summary>
    private static readonly CapabilityRule HeatAlone = new([DevicePart.HeatSensor]);

    /// <summary>The two sensors presence is read from.</summary>
    private static readonly DevicePart[] Sensors = [DevicePart.Radar, DevicePart.HeatSensor];

    /// <summary>
    /// The reading with each half taken out whose sensor the register doesn't hold as ok, named with its health, or
    /// whose health check can't see it, named as unseen. Asked after the read, it leaves out a sensor that failed or
    /// went unseen while it was read too.
    /// </summary>
    public PresenceReply KeepOkHalves(PresenceReading reading)
    {
        var radar = register.Check(RadarAlone);
        var heat = register.Check(HeatAlone);

        // Only the health check's sight counts here: its last health can't be trusted while it can't be seen.
        var unseen = register.UnseenOf(MonitoringKind.HealthCheck, Sensors);
        MonitoringFault[] unseenFaults =
            unseen.Count == 0 ? [] : [new MonitoringFault(MonitoringKind.HealthCheck, unseen)];

        return new PresenceReply(
            radar.IsMet && !unseen.Contains(DevicePart.Radar) ? reading.Radar : null,
            heat.IsMet && !unseen.Contains(DevicePart.HeatSensor) ? reading.Heat : null,
            [.. radar.Failing, .. heat.Failing],
            unseenFaults);
    }
}
