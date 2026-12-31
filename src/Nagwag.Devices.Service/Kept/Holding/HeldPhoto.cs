using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Service.Frames.Strip;

namespace Nagwag.Devices.Service.Kept.Holding;

/// <summary>
/// One photo held: the camera's own until it has its strip, and then the one with the strip alone. Whoever holds it
/// keeps it to one thread at a time.
/// </summary>
internal sealed class HeldPhoto(KeptNumber number, KeptShot shot, long heldSince)
{
    /// <summary>Its number.</summary>
    public KeptNumber Number { get; } = number;

    /// <summary>When it was taken in, on the steady clock.</summary>
    public long HeldSince { get; } = heldSince;

    /// <summary>How far it is.</summary>
    public StripStage Stage { get; private set; } = StripStage.Waiting;

    /// <summary>The photo as the camera gave it, until it has its strip.</summary>
    public KeptShot? Shot { get; private set; } = shot;

    /// <summary>The photo as it is given, once it has its strip.</summary>
    public KeptPicture? Picture { get; private set; }

    /// <summary>The bytes it takes now.</summary>
    public long Size { get; private set; } = shot.Frame.Jpeg.Length;

    /// <summary>Notes that somebody draws its strip now.</summary>
    public void BeginStrip() => Stage = StripStage.BeingDrawn;

    /// <summary>Notes that nobody draws its strip after all, so it waits for its turn again.</summary>
    public void WaitAgain() => Stage = StripStage.Waiting;

    /// <summary>
    /// Whether this drawn photo is this one, by the moment it was taken, which a strip never changes.
    /// </summary>
    public bool IsWhatWasDrawn(FrameWithStrip drawn) => Shot?.Frame.TakenAtUtc == drawn.Frame.TakenAtUtc;

    /// <summary>Puts the photo with its strip in the place of the camera's own.</summary>
    public void FinishStrip(FrameWithStrip drawn)
    {
        // Made first, so a photo that can't be told of leaves everything here as it was.
        Picture = KeptPicture.PictureOf(Number, Shot!, drawn);
        Size = drawn.Frame.Jpeg.Length;
        Shot = null;
        Stage = StripStage.Drawn;
    }

    /// <summary>
    /// How long it may be held at all: a short while until it has its strip, since readers wait for it, and then as
    /// long as any photo.
    /// </summary>
    public TimeSpan FindLongest(KeptLimits limits) =>
        Stage is StripStage.Drawn ? limits.MaxAge : limits.StripWithin;

    /// <summary>What it is lost for when its time is over.</summary>
    public GapReason FindReasonWhenOver() =>
        Stage is StripStage.Drawn ? GapReason.TooOld : GapReason.StripFailed;
}
