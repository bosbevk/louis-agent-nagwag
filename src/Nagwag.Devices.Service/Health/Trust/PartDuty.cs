using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Health.Trust;

/// <summary>
/// Whether a part does its job, which the gate, the device's readiness and the controller's own lights all ask. It
/// never says whether what a sensor reads counts, which stays with its trust.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: a camera that is too warm takes fewer pictures and goes on working</seealso>
internal static class PartDuty
{
    /// <summary>
    /// A part does its job while it is ok. The camera's module alone also does it while it is degraded.
    /// </summary>
    public static bool DoesItsJob(PartHealth health) =>
        (health.Part, health.Condition) switch
        {
            (_, PartCondition.Ok) => true,
            // By name, so any other part is refused until somebody has weighed what it does while degraded.
            (DevicePart.CameraModule, PartCondition.Degraded) => true,
            _ => false
        };
}
