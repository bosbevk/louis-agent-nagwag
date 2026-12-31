using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Service.Frames.Strip;

namespace Nagwag.Devices.Service.Kept.Holding;

/// <summary>
/// One photo held: the camera's own until it has its strip, and then the one with the strip alone. Whoever holds it
/// keeps it to one thread at a time.
/// </summary>
/// <param name="number">Its number.</param>
/// <param name="shot">The photo as the camera gave it.</param>
/// <param name="heldSince">When it was taken in, on the steady clock.</param>
/// <param name="heldAtUtc">The same moment by the time of day, to tell how old it was by then.</param>
internal sealed class HeldPhoto(KeptNumber number, KeptShot shot, long heldSince, DateTimeOffset heldAtUtc)
{
    /// <summary>
    /// The oldest a photo is believed to be as it comes in. More than that is a time of day that was set meanwhile.
    /// </summary>
    private static readonly TimeSpan OldestAsItCame = TimeSpan.FromSeconds(2);

    private readonly TimeSpan _ageAsItCame = TimeSpan.FromTicks(
        Math.Clamp((heldAtUtc - shot.Frame.TakenAtUtc).Ticks, 0, OldestAsItCame.Ticks));

    /// <summary>The photo as it is given, once it has its strip.</summary>
    private KeptPicture? _picture;

    /// <summary>Its number.</summary>
    public KeptNumber Number { get; } = number;

    /// <summary>When it was taken in, on the steady clock.</summary>
    public long HeldSince { get; } = heldSince;

    /// <summary>How far it is.</summary>
    public StripStage Stage { get; private set; } = StripStage.Waiting;

    /// <summary>The photo as the camera gave it, until it has its strip.</summary>
    public KeptShot? Shot { get; private set; } = shot;

    /// <summary>The bytes it takes now.</summary>
    public long Size { get; private set; } = shot.Frame.Jpeg.Length;

    /// <summary>Notes that somebody draws its strip now.</summary>
    public void BeginStrip() => Stage = StripStage.BeingDrawn;

    /// <summary>Notes that nobody draws its strip after all, so it waits for its turn again.</summary>
    public void WaitAgain() => Stage = StripStage.Waiting;

    /// <summary>The photo as it is given, with how old it is now, or none until it has its strip.</summary>
    /// <param name="held">How long it is held by now.</param>
    public KeptPicture? FindPicture(TimeSpan held) =>
        _picture is { } picture ? picture with { Facts = picture.Facts.ToldAt(_ageAsItCame + held) } : null;

    /// <summary>
    /// Whether this drawn photo is this one, by the moment it was taken, which a strip never changes.
    /// </summary>
    public bool IsWhatWasDrawn(FrameWithStrip drawn) => Shot?.Frame.TakenAtUtc == drawn.Frame.TakenAtUtc;

    /// <summary>Puts the photo with its strip in the place of the camera's own.</summary>
    public void FinishStrip(FrameWithStrip drawn)
    {
        // Made first, so a photo that can't be told of leaves everything here as it was.
        _picture = KeptPicture.PictureOf(Number, Shot!, drawn);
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
