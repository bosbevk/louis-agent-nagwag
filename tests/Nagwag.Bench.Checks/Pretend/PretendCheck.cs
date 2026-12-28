using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Checks.Pretend;

/// <summary>
/// Asks an Eye how it is before anything may order it, and lets only one through that has nothing real behind it.
/// </summary>
public static class PretendCheck
{
    /// <summary>
    /// The parts no Eye calls pretend, since the device service has no driver, real or pretend, for them yet.
    /// </summary>
    private static readonly DevicePart[] NoDriverYet =
        [DevicePart.ServoSupply, DevicePart.CoreSupply, DevicePart.Sonar, DevicePart.Microphones];

    /// <summary>
    /// Throws a <see cref="NotPretendException"/> unless what answers here says that every part of it is pretend.
    /// </summary>
    public static async Task RequireAsync(Uri address, EyeHealthLimits limits)
    {
        var health = (await EyeHealthReader.ReadAsync(address, limits)).Health;
        if (health is null || !IsAllPretend(health)) throw new NotPretendException(address);
    }

    /// <summary>
    /// Whether nothing real is behind this Eye. It must say of every part it could have that it is pretend, or of one
    /// with no driver yet that nobody watches it; a part the device gains later counts as real until it says so too.
    /// </summary>
    private static bool IsAllPretend(HealthReply health) => Enum.GetValues<DevicePart>().All(part => part switch
    {
        _ when health.PretendParts.Contains(part) => true,
        // The service's own memory for its pictures, the same on every Eye, with no hardware behind it.
        DevicePart.FrameStore => true,
        _ => NoDriverYet.Contains(part) && !IsAnswered(health, part)
    });

    /// <summary>
    /// Whether something answers for this part, well or badly. Of one with nothing behind it an Eye says that it isn't
    /// fitted or watched, or it says nothing.
    /// </summary>
    private static bool IsAnswered(HealthReply health, DevicePart part) => health.Parts.Any(known =>
        known.Part == part && known.Condition is not (PartCondition.NotFitted or PartCondition.NotMonitored));
}
