using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Service.Frames.Strip;

namespace Nagwag.Devices.Service.Kept;

/// <summary>One photo of a watch that may be handed out: its facts, and the photo with its strip.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record KeptPicture(KeptFacts Facts, FrameWithStrip Picture)
{
    /// <summary>The photo this shot became, once it had its number and its strip.</summary>
    public static KeptPicture PictureOf(KeptNumber number, KeptShot shot, FrameWithStrip withStrip)
    {
        // The time is the shot's own, so nothing the strip's drawing does can change when it was taken.
        // Its age is told anew with each read.
        var facts = new KeptFacts(number, shot.Frame.TakenAtUtc, ageMilliseconds: 0, withStrip.Frame.Jpeg.Length,
            MeasurementReply.Of(shot.CameraCelsius), shot.Movement, shot.IsLightSettled, withStrip.WriteReply());
        return new KeptPicture(facts, withStrip);
    }
}
