using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Opening;

/// <summary>
/// Whether an Eye with a real camera has a sensor that can notice somebody. Beside a pretend camera the whole Eye is a
/// pretend one, and nothing here changes what is said of it.
/// </summary>
/// <param name="CanNotice">Whether a sensor works, or the camera is pretend.</param>
/// <param name="Pretend">The one sensor of the two that is pretend beside a real camera and a real sensor.</param>
internal sealed record WorkingSensors(bool CanNotice, DevicePart? Pretend)
{
    private static readonly WorkingSensors Usual = new(CanNotice: true, Pretend: null);

    /// <summary>How the sensors of the Eye of this read stand.</summary>
    public static WorkingSensors Of(HealthRead opening, EyeParts parts)
    {
        if (opening.Health is not { } health || health.PretendParts.Contains(DevicePart.CameraModule)) return Usual;

        var there = IPresenceSensor.Parts.Where(part => IsThere(health, parts, part)).ToList();
        var pretend = there.Where(health.PretendParts.Contains).ToList();
        if (pretend.Count == there.Count) return new WorkingSensors(CanNotice: false, Pretend: null);

        return pretend is [var one] ? Usual with { Pretend = one } : Usual;
    }

    /// <summary>Whether the Eye has this sensor, and says neither that it is down nor that it can't see by it.
    /// </summary>
    private static bool IsThere(HealthReply health, EyeParts parts, DevicePart sensor) =>
        !parts.Lacks(sensor) &&
        !health.Parts.Any(part => part.Part == sensor &&
            part.Condition is PartCondition.NotFitted or PartCondition.Unavailable) &&
        !health.Monitoring.Any(fault => fault.Parts.Contains(sensor));
}
