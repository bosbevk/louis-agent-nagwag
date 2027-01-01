using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Packs.Watch.Photos.Losing;

/// <summary>The photos of the watch that were lost for one reason.</summary>
/// <param name="Cause">The reason.</param>
/// <param name="Photos">How many; 0 when nobody can know whether any were.</param>
/// <param name="At">When the last of them was known to be lost, in UTC.</param>
/// <param name="Away">How long the Eye couldn't be reached; nothing where that wasn't the reason.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PhotoLoss(
    LossCause Cause,
    long Photos,
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset At,
    TimeSpan Away)
{
    /// <summary>One photo that was lost here.</summary>
    public static PhotoLoss Of(LossCause cause, DateTimeOffset at) => new(cause, 1, at, TimeSpan.Zero);

    /// <summary>These two of the same reason as one.</summary>
    public PhotoLoss Join(PhotoLoss later) =>
        later with { Photos = Photos + later.Photos, Away = Away + later.Away };

    /// <summary>
    /// Why the Eye has no photo at a number. One that made way while the Eye couldn't be reached was lost to that.
    /// </summary>
    /// <param name="why">The Eye's own reason; none for a photo that came and can't be used.</param>
    /// <param name="wasAway">Whether the Eye couldn't be reached right before.</param>
    public static LossCause CauseOf(GapReason? why, bool wasAway) => why switch
    {
        GapReason.QueueFull or GapReason.TooOld => wasAway ? LossCause.Network : LossCause.EyeFull,
        GapReason.TooLarge => LossCause.TooLarge,
        GapReason.StripFailed or GapReason.StripsBehind => LossCause.EyeSlow,
        GapReason.CameraClosed or GapReason.CameraOpening or GapReason.CameraFailed => LossCause.Camera,
        GapReason.Heat => LossCause.TooWarm,
        null => LossCause.Damaged,
        _ => LossCause.Unknown
    };
}
