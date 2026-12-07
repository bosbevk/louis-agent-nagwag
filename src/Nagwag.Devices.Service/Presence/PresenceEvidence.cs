using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Trust;

namespace Nagwag.Devices.Service.Presence;

/// <summary>
/// Keeps of a presence reading only the halves whose sensor could be trusted from before the read to after it, and
/// names why each other half is empty, so a sensor's word that can't be trusted never counts for someone there or for
/// nobody there. The presence tool and the controller's sampler both read presence through it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: a presence reading counts only while its health check can see its sensor</seealso>
public sealed class PresenceEvidence(HealthRegister register)
{
    /// <summary>
    /// The two sensors' trust now, taken before a reading so the reading can be held to it afterwards.
    /// </summary>
    public IReadOnlyList<PartTrust> TrustNow() => register.TrustOf(IPresenceSensor.Parts);

    /// <summary>
    /// The reading with each half kept only when its sensor was trusted before the read and after it, with no change
    /// of trust between. Each other half is empty, and the reply names its sensor as it stands after the read, not
    /// ok or unseen, and whether its trust changed between the two snapshots.
    /// </summary>
    public PresenceReply KeepTrustedHalves(IReadOnlyList<PartTrust> before, PresenceReading reading)
    {
        var after = TrustNow();

        // Each sensor's two snapshots are paired by its part, whatever order either list is in.
        var pairs = after.Select(now => (Was: before.Single(was => was.Health.Part == now.Health.Part), Now: now))
            .ToDictionary(pair => pair.Now.Health.Part);
        bool Held(DevicePart part) => pairs[part].Was.HeldUntil(pairs[part].Now);

        // What the reply says of each sensor is how it stands after the read, and whether its trust moved between.
        DevicePart[] unseen = [.. after.Where(trust => !trust.Seen).Select(trust => trust.Health.Part)];
        MonitoringFault[] unseenFaults =
            unseen.Length == 0 ? [] : [new MonitoringFault(MonitoringKind.HealthCheck, unseen)];
        DevicePart[] changed =
        [
            .. after.Where(now => pairs[now.Health.Part].Was.Version != now.Version).Select(now => now.Health.Part)
        ];

        return new PresenceReply(
            Held(DevicePart.Radar) ? reading.Radar : null,
            Held(DevicePart.HeatSensor) ? reading.Heat : null,
            [.. after.Select(trust => trust.Health).Where(health => health.Condition != PartCondition.Ok)],
            unseenFaults,
            changed);
    }
}
